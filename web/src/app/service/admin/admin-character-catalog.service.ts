import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from 'src/environments/environment';

export type CatalogSource = 'skeeto' | 'ipip' | 'srd';

export interface CatalogCandidate {
    type: string;
    value: string;
    source?: CatalogSource | null;
    reference?: string | null;
    attribution?: string | null;
}

export interface CatalogItem extends CatalogCandidate {
    id: string;
}

export interface CatalogImportResult {
    inserted: number;
    skipped: { index: number; reason: string }[];
}

@Injectable({ providedIn: 'root' })
export class AdminCharacterCatalogService {
    private readonly http = inject(HttpClient);
    private readonly url = `${environment.api}/api/game/GameInfo`;

    list(type: string, search: string, page: number, pageSize: number) {
        let params = new HttpParams().set('page', page).set('pageSize', pageSize);
        if (type) params = params.set('type', type);
        if (search) params = params.set('search', search);
        return this.http.get<{ items: CatalogItem[]; total: number }>(this.url, { params });
    }

    update(id: string, value: string) {
        return this.http.put<CatalogItem>(`${this.url}/${id}`, { value });
    }

    deleteSelected(ids: string[]) {
        return this.http.post<{ deleted: number }>(`${this.url}/bulk-delete`, { ids });
    }

    preview(source: CatalogSource, style?: string, quantity?: number) {
        return this.http.post<CatalogCandidate[]>(`${this.url}/import/preview`, { source, style, quantity });
    }

    importItems(items: CatalogCandidate[]) {
        return this.http.post<CatalogImportResult>(`${this.url}/import`, { items });
    }
}
