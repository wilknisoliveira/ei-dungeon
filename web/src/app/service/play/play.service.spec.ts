import { TestBed } from '@angular/core/testing';
import { AuthService } from '../auth/auth.service';
import { PlayService } from './play.service';

describe('PlayService streaming', () => {
    let service: PlayService;
    let auth: jasmine.SpyObj<AuthService>;

    beforeEach(() => {
        auth = jasmine.createSpyObj<AuthService>('AuthService', [
            'getAuthToken', 'isTokenExpired', 'refreshSession', 'reportSessionExpired',
        ]);
        TestBed.configureTestingModule({ providers: [{ provide: AuthService, useValue: auth }] });
        service = TestBed.inject(PlayService);
    });

    it('renews and retries the streaming request with the new Bearer token', async () => {
        auth.getAuthToken.and.returnValue('old-access');
        auth.isTokenExpired.and.returnValue(false);
        auth.refreshSession.and.resolveTo('new-access');
        const fetch = spyOn(window, 'fetch').and.returnValues(
            Promise.resolve(new Response(null, { status: 401 })),
            Promise.resolve(new Response('[{"text":"new scene"}]')),
        );
        const onChunk = jasmine.createSpy('onChunk');
        const newPlay = { gameId: 'game', prompt: 'walk' };

        await service.streamNewPlay(newPlay, onChunk);

        expect(auth.refreshSession).toHaveBeenCalledOnceWith('old-access');
        expect(fetch.calls.count()).toBe(2);
        expect(fetch.calls.mostRecent().args[1]?.headers).toEqual(jasmine.objectContaining({ Authorization: 'Bearer new-access' }));
        expect(onChunk).toHaveBeenCalledWith({ text: 'new scene' });
    });

    it('restores before streaming when no access token is available', async () => {
        auth.getAuthToken.and.returnValue('');
        auth.isTokenExpired.and.returnValue(true);
        auth.refreshSession.and.resolveTo('restored');
        const fetch = spyOn(window, 'fetch').and.resolveTo(new Response('[]'));

        await service.streamNewPlay({ gameId: 'game', prompt: 'walk' }, () => undefined);

        expect(fetch.calls.count()).toBe(1);
        expect(fetch.calls.first().args[1]?.headers).toEqual(jasmine.objectContaining({ Authorization: 'Bearer restored' }));
    });
});
