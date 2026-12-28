import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Drink, DrinkCategory, Page, ProposeDrinkRequest } from './api.models';

const DRINKS = '/api/v1/drinks';
const ADMIN = '/api/v1/admin/drinks';

/** The catalog: search of approved drinks, proposals, admin review. */
@Injectable({ providedIn: 'root' })
export class CatalogApi {
  private readonly http = inject(HttpClient);

  search(text: string, category: DrinkCategory | null, page = 1): Promise<Page<Drink>> {
    let params = new HttpParams().set('q', text).set('page', page);
    if (category) {
      params = params.set('category', category);
    }
    return firstValueFrom(this.http.get<Page<Drink>>(DRINKS, { params }));
  }

  propose(request: ProposeDrinkRequest): Promise<Drink> {
    return firstValueFrom(this.http.post<Drink>(`${DRINKS}/proposals`, request));
  }

  myProposals(page = 1): Promise<Page<Drink>> {
    return firstValueFrom(this.http.get<Page<Drink>>(`${DRINKS}/proposals/mine`, { params: { page } }));
  }

  pending(page = 1): Promise<Page<Drink>> {
    return firstValueFrom(this.http.get<Page<Drink>>(`${ADMIN}/pending`, { params: { page } }));
  }

  review(id: string, decision: 'Approve' | 'Reject'): Promise<Drink> {
    return firstValueFrom(this.http.post<Drink>(`${ADMIN}/${id}/review`, { decision }));
  }
}
