import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { ProfileUpdateRequest } from '../models';

@Injectable({ providedIn: 'root' })
export class ProfileUpdateRequestService {
  private base = `${environment.apiUrl}/ProfileUpdateRequest`;
  constructor(private http: HttpClient) {}

  /** Submit a profile update request (non-admin users). */
  submitRequest(dto: { requestedName?: string; requestedPhone?: string }) {
    return this.http.post<{ message: string }>(this.base, dto);
  }

  /** Get the calling user's latest request. */
  getMyRequest() {
    return this.http.get<ProfileUpdateRequest | null>(`${this.base}/mine`);
  }

  /** Get all pending requests (Admin). */
  getPending() {
    return this.http.get<ProfileUpdateRequest[]>(`${this.base}/pending`);
  }

  /** Admin approve or reject. */
  review(requestId: number, approve: boolean, adminNote?: string) {
    return this.http.patch<{ message: string }>(`${this.base}/${requestId}/review`, { approve, adminNote });
  }
}
