import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from 'src/environments/environment';

import { GameService } from './game.service';

describe('GameService', () => {
    let service: GameService;
    let http: HttpTestingController;

    beforeEach(() => {
        TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
        service = TestBed.inject(GameService);
        http = TestBed.inject(HttpTestingController);
    });

    afterEach(() => http.verify());

    it('requests a suggestion with the adventure language and operation identity', () => {
        const request = { gameLanguage: 'Spanish', operationId: 'operation-id' };
        const next = jasmine.createSpy('suggestion');
        service.generateCharacter(request).subscribe(next);
        const call = http.expectOne(`${environment.api}/api/game/character-suggestion`);
        expect(call.request.method).toBe('POST');
        expect(call.request.body).toEqual(request);
        const result = { protagonistName: 'Neris Vell', protagonistRace: 'Elf', sparkCharged: true };
        call.flush(result);
        expect(next).toHaveBeenCalledOnceWith(result);
    });

    it('forwards a generation failure so the form can handle the Spark state', () => {
        const error = jasmine.createSpy('error');
        service.generateCharacter({ gameLanguage: 'English' }).subscribe({ error });
        http.expectOne(`${environment.api}/api/game/character-suggestion`)
            .flush({ code: 'sparks_insufficient' }, { status: 409, statusText: 'Conflict' });
        expect(error.calls.mostRecent().args[0].error.code).toBe('sparks_insufficient');
    });
});
