import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { CourseDeletionRequest } from '../models';

@Injectable({ providedIn: 'root' })
export class CourseDeletionRequestService {
  private base = `${environment.apiUrl}/CourseDeletionRequest`;
  constructor(private http: HttpClient) {}

  requestDeletion(courseId: number, reason: string) {
    return this.http.post<CourseDeletionRequest>(`${this.base}/${courseId}`, { reason });
  }

  getMyRequests() {
    return this.http.get<CourseDeletionRequest[]>(`${this.base}/mine`);
  }

  getPending() {
    return this.http.get<CourseDeletionRequest[]>(`${this.base}/pending`);
  }

  review(requestId: number, approve: boolean, adminNote?: string) {
    return this.http.patch<CourseDeletionRequest>(`${this.base}/${requestId}/review`, { approve, adminNote });
  }
}
