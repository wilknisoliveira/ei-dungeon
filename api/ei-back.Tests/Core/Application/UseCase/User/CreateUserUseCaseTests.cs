using ei_back.Core.Application.Utils;
using ei_back.Core.Domain.DomainExceptions;
using ei_back.Core.Application.Service.Verification.Interfaces;
using AutoMapper;
using ei_back.Core.Application.Repository;
using ei_back.Core.Application.UseCase.User;
using ei_back.Core.Application.UseCase.User.Dtos;
using ei_back.Core.Application.UseCase.User.Interfaces;
using ei_back.Core.Domain.Enums;
using ei_back.Infrastructure.Exceptions.ExceptionTypes;
using UserEntity = ei_back.Core.Domain.Entity.User;

namespace ei_back.Tests.Core.Application.UseCase.User
{
    public class CreateUserUseCaseTests
    {
        private readonly IUserRepository _userRepository;
        private readonly IMapper _mapper;
        private readonly ICreateUserUseCase _useCase;

        public CreateUserUseCaseTests()
        {
            _userRepository = A.Fake<IUserRepository>();
            _mapper = A.Fake<IMapper>();
            A.CallTo(() => _userRepository.FindByEmail(A<string>._, A<CancellationToken>._)).Returns((UserEntity?)null);
            _useCase = new CreateUserUseCase(_userRepository, _mapper, new TestUnitOfWork(), A.Fake<IVerificationFlowService>());
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task Signup_UsesSingleCommit_AndOnlyDeliversAfterSuccessfulPersistence(bool conflict)
        {
            var users = A.Fake<IUserRepository>();
            var mapper = A.Fake<IMapper>();
            var unitOfWork = A.Fake<IUnitOfWork>();
            var flow = A.Fake<IVerificationFlowService>();
            var request = new UserDtoRequest { Email = "new@example.com", Password = "password123", AcceptedTermsVersion = RegistrationTerms.CurrentVersion };
            var user = new UserEntity(request.Email, request.Password, UserRole.CommonUser);
            A.CallTo(() => users.FindByEmail(A<string>._, A<CancellationToken>._)).Returns((UserEntity?)null);
            A.CallTo(() => mapper.Map<UserEntity>(request)).Returns(user);
            A.CallTo(() => users.CreateAsync(user, CancellationToken.None)).Returns(user);
            var delivery = new ei_back.Core.Application.Service.Verification.CodeDelivery(user.Email, "000123", VerificationCodePurpose.EmailVerification, TimeSpan.FromMinutes(10));
            A.CallTo(() => flow.PrepareAsync(user, VerificationCodePurpose.EmailVerification, CancellationToken.None)).Returns(delivery);
            var committed = false;
            A.CallTo(() => unitOfWork.CommitAsync(CancellationToken.None)).ReturnsLazily(() =>
            {
                if (conflict) throw new PersistenceConflictException();
                committed = true;
                return Task.FromResult(2);
            });
            A.CallTo(() => flow.DeliverAsync(delivery, CancellationToken.None)).Invokes(() => committed.Should().BeTrue());
            var useCase = new CreateUserUseCase(users, mapper, unitOfWork, flow);
            if (conflict)
            {
                Func<Task> act = () => useCase.Handler(request);
                await act.Should().ThrowAsync<ei_back.Core.Domain.DomainExceptions.RegistrationConflictException>();
                A.CallTo(() => flow.DeliverAsync(delivery, CancellationToken.None)).MustNotHaveHappened();
            }
            else
            {
                await useCase.Handler(request);
                A.CallTo(() => flow.DeliverAsync(delivery, CancellationToken.None)).MustHaveHappenedOnceExactly();
            }
            A.CallTo(() => unitOfWork.CommitAsync(CancellationToken.None)).MustHaveHappenedOnceExactly();
            FakeItEasy.Fake.GetCalls(unitOfWork).Should().NotContain(call => call.Method.Name == "ExecuteInTransactionAsync");
        }
        [Theory]
        [InlineData(null, "terms_acceptance_required")]
        [InlineData("", "terms_acceptance_required")]
        [InlineData("previous", "terms_version_outdated")]
        public async Task Handler_WithoutCurrentAcceptance_DoesNotCreateUser(string? version, string expectedCode)
        {
            var request = new UserDtoRequest { Email = "new@example.com", Password = "password123", AcceptedTermsVersion = version };
            Func<Task> act = () => _useCase.Handler(request);
            (await act.Should().ThrowAsync<TermsAcceptanceException>()).Which.Code.Should().Be(expectedCode);
            A.CallTo(() => _userRepository.CreateAsync(A<UserEntity>._, A<CancellationToken>._)).MustNotHaveHappened();
        }

        [Fact]
        public async Task Handler_WhenEmailAlreadyExists_ThrowsBadRequestException()
        {
            var request = new UserDtoRequest
            {
                Password = "pass123",
                AcceptedTermsVersion = RegistrationTerms.CurrentVersion,
                Email = "e@e.com"
            };
            var existingUser = new UserEntity("e@e.com", "hash", UserRole.CommonUser);

            A.CallTo(() => _userRepository.FindByEmail(request.Email.ToUpperInvariant(), CancellationToken.None))
                .Returns(Task.FromResult<UserEntity?>(existingUser));

            Func<Task> act = () => _useCase.Handler(request);

            await act.Should().ThrowAsync<BadRequestException>().WithMessage("Invalid registration data.");
        }

        [Fact]
        public async Task Handler_WhenValidRequest_CreatesUserAndReturnsDto()
        {
            var request = new UserDtoRequest
            {
                Password = "pass123",
                AcceptedTermsVersion = RegistrationTerms.CurrentVersion,
                Email = "new@test.com"
            };

            var mappedUser = new UserEntity("new@test.com", "pass123", UserRole.CommonUser);
            var savedUser = new UserEntity("new@test.com", "$2a$11$hashedpassword", UserRole.CommonUser);
            typeof(ei_back.Core.Domain.Entity.Base).GetProperty("Id")!.SetValue(savedUser, Guid.NewGuid());

            var response = new UserDtoResponse
            {
                Email = "new@test.com"
            };

            A.CallTo(() => _userRepository.FindByEmail(request.Email, CancellationToken.None))
                .Returns(Task.FromResult<UserEntity?>(null));
            A.CallTo(() => _mapper.Map<UserEntity>(request))
                .Returns(mappedUser);
            A.CallTo(() => _userRepository.CreateAsync(A<UserEntity>.That.Matches(u => u.Email == request.Email), CancellationToken.None))
                .Returns(Task.FromResult(savedUser));
            A.CallTo(() => _mapper.Map<UserDtoResponse>(savedUser))
                .Returns(response);

            var result = await _useCase.Handler(request);

            result.Should().Be(response);
            mappedUser.Role.Should().Be(UserRole.CommonUser);
            mappedUser.AcceptedTermsVersion.Should().Be(RegistrationTerms.CurrentVersion);
            mappedUser.TermsAcceptedAtUtc.Should().Be(mappedUser.CreatedAt);
        }
    }
}
