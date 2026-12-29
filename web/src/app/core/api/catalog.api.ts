import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { CorrectDrinkRequest, Drink, DrinkCategory, LabelImageFailures, LabelMatches, Page, ProposeDrinkRequest, ReviewOrigin } from './api.models';

const DRINKS = '/api/v1/drinks';
const ADMIN = '/api/v1/admin/drinks';

/** The catalog: search of the listed drinks, proposals and their label photos, admin review. */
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

  get(id: string): Promise<Drink> {
    return firstValueFrom(this.http.get<Drink>(`${DRINKS}/${encodeURIComponent(id)}`));
  }

  /** The approved drinks a label is about, from the text read on its photo. */
  matchLabel(text: string, category: DrinkCategory | null): Promise<LabelMatches> {
    return firstValueFrom(this.http.post<LabelMatches>(`${DRINKS}/label-matches`, { text, category }));
  }

  propose(request: ProposeDrinkRequest): Promise<Drink> {
    return firstValueFrom(this.http.post<Drink>(`${DRINKS}/proposals`, request));
  }

  myProposals(page = 1): Promise<Page<Drink>> {
    return firstValueFrom(this.http.get<Page<Drink>>(`${DRINKS}/proposals/mine`, { params: { page } }));
  }

  /** The label photo (the proposer while the drink is in review, or an admin): replaces the previous one. */
  uploadLabel(id: string, file: Blob): Promise<Drink> {
    return firstValueFrom(
      this.http.post<Drink>(`${DRINKS}/${encodeURIComponent(id)}/label`, file, { headers: { 'Content-Type': file.type || 'application/octet-stream' } }),
    );
  }

  pending(origin: ReviewOrigin, page = 1): Promise<Page<Drink>> {
    return firstValueFrom(this.http.get<Page<Drink>>(`${ADMIN}/pending`, { params: { origin, page } }));
  }

  failedLabels(): Promise<LabelImageFailures> {
    return firstValueFrom(this.http.get<LabelImageFailures>(`${ADMIN}/label-images/failed`));
  }

  /** Puts the given-up label photos back in the download queue. */
  requeueFailedLabels(): Promise<LabelImageFailures> {
    return firstValueFrom(this.http.post<LabelImageFailures>(`${ADMIN}/label-images/failed/requeue`, null));
  }

  /** Corrects a drink in review, before approving it. */
  correct(id: string, request: CorrectDrinkRequest): Promise<Drink> {
    return firstValueFrom(this.http.put<Drink>(`${ADMIN}/${encodeURIComponent(id)}`, request));
  }

  review(id: string, decision: 'Approve' | 'Reject'): Promise<Drink> {
    return firstValueFrom(this.http.post<Drink>(`${ADMIN}/${id}/review`, { decision }));
  }
}
