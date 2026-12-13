import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from 'src/environments/environment';
import { AdminCharacterCatalogService } from './admin-character-catalog.service';

describe('AdminCharacterCatalogService', () => {
    const url = `${environment.api}/api/game/GameInfo`;
    let service: AdminCharacterCatalogService;
    let http: HttpTestingController;

    beforeEach(() => {
        TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
        service = TestBed.inject(AdminCharacterCatalogService);
        http = TestBed.inject(HttpTestingController);
    });

    afterEach(() => http.verify());

    it('sends the applied text/type filters and a one-based page', () => {
        service.list('Occupation', 'mágico', 2, 25).subscribe();
        const call = http.expectOne(request => request.url === url);
        expect(call.request.method).toBe('GET');
        expect(call.request.params.get('type')).toBe('Occupation');
        expect(call.request.params.get('search')).toBe('mágico');
        expect(call.request.params.get('page')).toBe('2');
        expect(call.request.params.get('pageSize')).toBe('25');
        call.flush({ items: [], total: 0 });
    });

    it('edits a value, submits exact deletion IDs and separates preview from import', () => {
        service.update('id-1', 'Mágico').subscribe();
        const edit = http.expectOne(`${url}/id-1`);
        expect(edit.request.method).toBe('PUT');
        expect(edit.request.body).toEqual({ value: 'Mágico' });
        edit.flush(null);

        service.deleteSelected(['id-1', 'id-5']).subscribe();
        const deletion = http.expectOne(`${url}/bulk-delete`);
        expect(deletion.request.body).toEqual({ ids: ['id-1', 'id-5'] });
        deletion.flush({ deleted: 2 });

        service.preview('skeeto', 'soft', 12).subscribe();
        const preview = http.expectOne(`${url}/import/preview`);
        expect(preview.request.body).toEqual({ source: 'skeeto', style: 'soft', quantity: 12 });
        preview.flush([]);

        const items = [{ type: 'CharacterName', value: 'Néris' }];
        service.importItems(items).subscribe();
        const save = http.expectOne(`${url}/import`);
        expect(save.request.body).toEqual({ items });
        save.flush({ inserted: 1, skipped: [] });
    });

    it('forwards a source failure without writing a batch', () => {
        const error = jasmine.createSpy('error');
        service.preview('skeeto').subscribe({ error });
        http.expectOne(`${url}/import/preview`).flush({}, { status: 400, statusText: 'Bad Request' });
        expect(error).toHaveBeenCalledTimes(1);
    });
});
