import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { Team, CreateTeamRequest, UpdateTeamRequest, TeamMemberAttendance } from '../models';

@Injectable({ providedIn: 'root' })
export class TeamService {
  private base = `${environment.apiUrl}/Team`;
  constructor(private http: HttpClient) {}

  getMyTeams() {
    return this.http.get<Team[]>(this.base);
  }

  getMyMemberships() {
    return this.http.get<Team[]>(`${this.base}/my-teams`);
  }

  createTeam(req: CreateTeamRequest) {
    return this.http.post<Team>(this.base, req);
  }

  updateTeam(teamId: number, req: UpdateTeamRequest) {
    return this.http.put<Team>(`${this.base}/${teamId}`, req);
  }

  deleteTeam(teamId: number) {
    return this.http.delete<void>(`${this.base}/${teamId}`);
  }

  assignCourse(teamId: number, courseId: number, deadline?: string | null) {
    return this.http.post<{ message: string }>(`${this.base}/${teamId}/assign-course`, { courseId, deadline });
  }

  removeCourse(teamId: number, courseId: number) {
    return this.http.delete<{ message: string }>(`${this.base}/${teamId}/courses/${courseId}`);
  }

  getTeamAttendance(teamId: number) {
    return this.http.get<TeamMemberAttendance[]>(`${this.base}/${teamId}/attendance`);
  }

  withdrawMember(teamId: number, employeeId: number, courseId: number) {
    return this.http.patch<{ message: string }>(
      `${this.base}/${teamId}/members/${employeeId}/courses/${courseId}/withdraw`, {}
    );
  }

  completeMember(teamId: number, employeeId: number, courseId: number) {
    return this.http.patch<{ message: string }>(
      `${this.base}/${teamId}/members/${employeeId}/courses/${courseId}/complete`, {}
    );
  }

  setDeadline(teamId: number, courseId: number, deadline: string | null) {
    return this.http.patch<{ message: string }>(
      `${this.base}/${teamId}/courses/${courseId}/deadline`, { deadline }
    );
  }

  assignCourseToMember(teamId: number, employeeId: number, courseId: number) {
    return this.http.post<{ message: string; alreadyEnrolled: boolean }>(
      `${this.base}/${teamId}/members/${employeeId}/assign-course`, { courseId }
    );
  }
}
