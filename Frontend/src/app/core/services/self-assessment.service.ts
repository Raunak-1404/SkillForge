import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { SelfAssessmentItem, CreateSelfAssessmentRequest, SkillGapItem } from '../models';

@Injectable({ providedIn: 'root' })
export class SelfAssessmentService {
  private base = `${environment.apiUrl}/SelfAssessment`;
  constructor(private http: HttpClient) {}

  getAll(status?: string) {
    let params = new HttpParams();
    if (status) params = params.set('status', status);
    return this.http.get<SelfAssessmentItem[]>(this.base, { params });
  }

  getMine() {
    return this.http.get<SelfAssessmentItem[]>(`${this.base}/mine`);
  }

  submit(payload: CreateSelfAssessmentRequest) {
    return this.http.post<SelfAssessmentItem>(this.base, payload);
  }

  acknowledge(id: number) {
    return this.http.patch<SelfAssessmentItem>(`${this.base}/${id}/acknowledge`, {});
  }

  convertToGap(id: number) {
    return this.http.patch<{ selfAssessment: SelfAssessmentItem; createdGap: SkillGapItem }>(
      `${this.base}/${id}/convert-to-gap`, {}
    );
  }
}
