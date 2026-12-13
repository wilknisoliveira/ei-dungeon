import { ComponentFixture, TestBed } from '@angular/core/testing';
import { NoopAnimationsModule } from '@angular/platform-browser/animations';
import { of, throwError } from 'rxjs';
import { AdminCharacterCatalogService } from 'src/app/service/admin/admin-character-catalog.service';
import { AdminCharacterCatalogComponent } from './admin-character-catalog.component';

describe('AdminCharacterCatalogComponent', () => {
    let fixture: ComponentFixture<AdminCharacterCatalogComponent>;
    let component: AdminCharacterCatalogComponent;
    let service: jasmine.SpyObj<AdminCharacterCatalogService>;

    beforeEach(() => {
        service = jasmine.createSpyObj<AdminCharacterCatalogService>('catalog', ['list', 'update', 'deleteSelected', 'preview', 'importItems']);
        service.list.and.returnValue(of({
            items: ['1', '2', '3', '4', '5', '6'].map(id => ({ id, type: 'Occupation', value: `Item ${id}` })),
            total: 6,
        }));
        TestBed.configureTestingModule({
            imports: [AdminCharacterCatalogComponent, NoopAnimationsModule],
            providers: [{ provide: AdminCharacterCatalogService, useValue: service }],
        });
        fixture = TestBed.createComponent(AdminCharacterCatalogComponent);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    it('applies text and type filters at the first page', () => {
        component.search = '  Garde  ';
        component.type = 'Occupation';
        component.pageIndex = 4;
        component.applyFilters();
        expect(service.list.calls.mostRecent().args).toEqual(['Occupation', 'Garde', 1, 25]);
    });

    it('deletes exactly the five selected entries only after confirmation', () => {
        for (const id of ['1', '2', '3', '4', '5']) component.toggleSelection(id, true);
        service.deleteSelected.and.returnValue(of({ deleted: 5 }));
        component.confirmDelete();
        expect(service.deleteSelected).not.toHaveBeenCalled();
        component.deleteConfirmation = true;
        component.confirmDelete();
        expect(service.deleteSelected).toHaveBeenCalledOnceWith(['1', '2', '3', '4', '5']);
        expect(component.selected().size).toBe(0);
        expect(component.status()).toBe('5 deleted.');
    });

    it('saves edits and reports the batch result from the server', () => {
        component.editing = { id: '5', value: 'Cartógrafo' };
        service.update.and.returnValue(of({ id: '5', type: 'Occupation', value: 'Cartógrafo' }));
        component.saveEdit();
        expect(service.update).toHaveBeenCalledOnceWith('5', 'Cartógrafo');

        component.adding.set(true);
        component.batchJson.set('[{"type":"Occupation","value":"Cartógrafo"}]');
        service.importItems.and.returnValue(of({ inserted: 0, skipped: [{ index: 0, reason: 'duplicate' }] }));
        component.importBatch();
        expect(service.importItems).toHaveBeenCalledOnceWith([{ type: 'Occupation', value: 'Cartógrafo' }]);
        expect(component.status()).toBe('0 added, 1 skipped.');
        expect(component.adding()).toBeFalse();
        expect(component.batchJson()).toBe('');
    });

    it('reports malformed JSON and retired types before submitting a batch', () => {
        component.adding.set(true);
        component.batchJson.set('[{');
        fixture.detectChanges();
        const host: HTMLElement = fixture.nativeElement;
        expect(host.querySelector('#catalog-json-error')?.textContent).toContain('Invalid JSON syntax');
        expect(host.querySelector<HTMLButtonElement>('.entry-editor button[type="submit"]')?.disabled).toBeTrue();

        component.batchJson.set('[{"type":"CharacterRace","value":"Elf"}]');
        expect(component.batch().error).toContain('Item 1 has an unsupported type');
        component.importBatch();
        expect(service.importItems).not.toHaveBeenCalled();
    });

    it('loads a selected JSON file for review and waits for explicit import', async () => {
        const value = 'Cartógrafa';
        const json = JSON.stringify([{ type: 'Occupation', value }]);
        component.adding.set(true);
        fixture.detectChanges();
        const host: HTMLElement = fixture.nativeElement;
        const input = host.querySelector<HTMLInputElement>('input[type="file"]')!;
        const files = new DataTransfer();
        files.items.add(new File([json], 'occupations.JSON'));
        input.files = files.files;
        const loadFile = spyOn(component, 'loadBatchFile').and.callThrough();

        input.dispatchEvent(new Event('change'));
        await loadFile.calls.mostRecent().returnValue;

        expect(component.batchJson()).toBe(json);
        expect(input.files?.length).toBe(0);
        expect(service.importItems).not.toHaveBeenCalled();

        service.importItems.and.returnValue(of({ inserted: 1, skipped: [] }));
        fixture.detectChanges();
        host.querySelector<HTMLButtonElement>('.entry-editor button[type="submit"]')!.click();
        expect(service.importItems).toHaveBeenCalledOnceWith([{ type: 'Occupation', value }]);
    });

    it('reports malformed file contents and preserves them for correction', async () => {
        const input = document.createElement('input');
        input.type = 'file';
        const files = new DataTransfer();
        files.items.add(new File(['[{'], 'broken.json'));
        input.files = files.files;

        await component.loadBatchFile(input);
        component.importBatch();

        expect(component.batchJson()).toBe('[{');
        expect(component.batch().error).toContain('Invalid JSON syntax');
        expect(service.importItems).not.toHaveBeenCalled();
    });

    it('preserves the JSON when submitting fails', () => {
        const json = '[{"type":"Occupation","value":"Cartographer"},{"type":"Motivation","value":"Recover a ledger."}]';
        component.adding.set(true);
        component.batchJson.set(json);
        service.importItems.and.returnValue(throwError(() => new Error('Unavailable')));

        component.importBatch();

        expect(service.importItems).toHaveBeenCalledOnceWith([
            { type: 'Occupation', value: 'Cartographer' },
            { type: 'Motivation', value: 'Recover a ledger.' },
        ]);
        expect(component.batchJson()).toBe(json);
        expect(component.adding()).toBeTrue();
        expect(component.actionError()).toBe('The import could not be saved.');
    });

    it('previews without saving and only imports selected and reviewed values with provenance', () => {
        service.preview.and.returnValue(of([
            { type: 'CharacterName', value: 'Neris', source: 'skeeto', reference: 'Skeeto reference' },
            { type: 'CharacterName', value: 'Selora', source: 'skeeto', reference: 'Skeeto reference' },
        ]));
        component.preview();
        expect(service.preview).toHaveBeenCalledOnceWith('skeeto', 'soft', 20);
        expect(service.importItems).not.toHaveBeenCalled();
        component.candidates[0].value = 'Néris Vell';
        component.candidates[1].selected = false;

        service.importItems.and.returnValue(of({ inserted: 0, skipped: [{ index: 0, reason: 'duplicate' }] }));
        fixture.detectChanges();
        const host: HTMLElement = fixture.nativeElement;
        const importButton = host.querySelector<HTMLButtonElement>('.preview-list + button');
        expect(importButton?.textContent?.trim()).toBe('Import selected');
        importButton!.click();
        fixture.detectChanges();
        expect(service.importItems).toHaveBeenCalledOnceWith([{
            type: 'CharacterName', value: 'Néris Vell',
            source: 'skeeto', reference: 'Skeeto reference',
        }]);
        expect(host.querySelector('.preview-list')).toBeNull();
        expect(host.contains(importButton)).toBeFalse();
        expect(host.querySelector('p[role="status"]')?.textContent?.trim()).toBe('0 added, 1 skipped.');
        expect(host.textContent).not.toContain('Selected row');
    });

    it('keeps the reviewed candidates available when an import fails', () => {
        const candidate = { type: 'Occupation', value: 'Cartographer', selected: true };
        component.candidates = [candidate];
        service.importItems.and.returnValue(throwError(() => new Error('Unavailable')));

        component.importCandidates();

        expect(component.candidates).toEqual([candidate]);
        expect(component.actionError()).toBe('The import could not be saved.');
    });

    it('leaves the catalog alone when previewing a source fails', () => {
        service.preview.and.returnValue(throwError(() => new Error('Unavailable')));
        component.preview();
        expect(component.actionError()).toContain('could not be loaded');
        expect(component.candidates).toEqual([]);
        expect(service.importItems).not.toHaveBeenCalled();
        expect(component.items().length).toBe(6);
    });
});
