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

    it('saves edits and allows the server to validate a manual entry', () => {
        component.editing = { id: '5', value: 'Cartógrafo' };
        service.update.and.returnValue(of({ id: '5', type: 'Occupation', value: 'Cartógrafo' }));
        component.saveEdit();
        expect(service.update).toHaveBeenCalledOnceWith('5', 'Cartógrafo');

        component.newValue = 'Cartógrafo';
        service.importItems.and.returnValue(of({ inserted: 0, skipped: [{ index: 0, reason: 'duplicate' }] }));
        component.addEntry();
        expect(component.actionError()).toContain('Already in the catalog');
    });

    it('previews without saving and only imports selected and reviewed values with provenance', () => {
        component.source = 'ipip';
        service.preview.and.returnValue(of([
            { type: 'PersonalityTrait', value: 'Am quiet around strangers', source: 'ipip', reference: 'IPIP reference' },
            { type: 'PersonalityTrait', value: 'Takes charge', source: 'ipip', reference: 'IPIP reference' },
        ]));
        component.preview();
        expect(service.preview).toHaveBeenCalledOnceWith('ipip', undefined, undefined);
        expect(service.importItems).not.toHaveBeenCalled();
        component.candidates[0].value = 'É reservado com pessoas desconhecidas';
        component.candidates[1].selected = false;

        service.importItems.and.returnValue(of({ inserted: 0, skipped: [{ index: 0, reason: 'duplicate' }] }));
        component.importCandidates();
        expect(service.importItems).toHaveBeenCalledOnceWith([{
            type: 'PersonalityTrait', value: 'É reservado com pessoas desconhecidas',
            source: 'ipip', reference: 'IPIP reference',
        }]);
        expect(component.importResult?.skipped).toEqual([{ index: 0, reason: 'duplicate' }]);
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
