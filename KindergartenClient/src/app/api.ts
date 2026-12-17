import { HttpClient, HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import { tap } from 'rxjs';

export interface ChildInput {
  name: string;
  birthDate: string;
  groupId: number;
}

export interface Child extends ChildInput {
  id: number;
}

export interface GroupInput {
  name: string;
  minAge: number;
  maxAge: number;
  capacity: number;
}

export interface Group extends GroupInput {
  id: number;
}

export interface RosterChild {
  id: number;
  name: string;
  age: number;
}

export interface ChildWithGroup extends RosterChild {
  groupName: string;
}

export interface Roster {
  group: Group;
  children: RosterChild[];
}

export interface Occupancy {
  id: number;
  name: string;
  capacity: number;
  enrolled: number;
  freePlaces: number;
}

export interface Session {
  token: string;
  role: 'Admin' | 'Reader';
  expiresAt: string;
}

export type DirectoryKind = 'children' | 'groups';

const sessionKey = 'kindergarten-session';

@Injectable({ providedIn: 'root' })
export class Auth {
  private readonly http = inject(HttpClient);
  private readonly current = signal<Session | null>(null);
  private expiryTimer: number | undefined;
  readonly session = this.current.asReadonly();

  constructor() {
    try {
      const saved = JSON.parse(sessionStorage.getItem(sessionKey) ?? 'null') as Session | null;
      if (saved?.token && Date.parse(saved.expiresAt) > Date.now()) this.store(saved);
    } catch {
      this.signOut();
    }
  }

  signIn(username: string, password: string) {
    return this.http.post<Session>('/api/auth/login', { username, password }).pipe(
      tap(session => this.store(session)),
    );
  }

  signOut() {
    window.clearTimeout(this.expiryTimer);
    this.current.set(null);
    try { sessionStorage.removeItem(sessionKey); } catch { /* Storage can be disabled. */ }
  }

  private store(session: Session) {
    window.clearTimeout(this.expiryTimer);
    this.current.set(session);
    try { sessionStorage.setItem(sessionKey, JSON.stringify(session)); } catch { /* Use memory. */ }
    this.expiryTimer = window.setTimeout(() => this.signOut(), Date.parse(session.expiresAt) - Date.now());
  }
}

export const authorizeApi: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith('/api/') || request.url === '/api/auth/login') return next(request);

  const auth = inject(Auth);
  const token = auth.session()?.token;
  if (!token) return next(request);

  return next(request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })).pipe(
    tap({ error: (error: unknown) => {
      if (error instanceof HttpErrorResponse && error.status === 401 && auth.session()?.token === token) {
        auth.signOut();
      }
    } }),
  );
};

export function requireSession(url: string, adminOnly = false) {
  const session = inject(Auth).session();
  const router = inject(Router);
  if (!session) return router.createUrlTree(['/login'], { queryParams: { returnUrl: url } });
  if (adminOnly && session.role !== 'Admin') return router.createUrlTree([url.split('/')[1]]);
  return true;
}

@Injectable({ providedIn: 'root' })
export class Api {
  private readonly http = inject(HttpClient);

  children() { return this.http.get<Child[]>('/api/children'); }
  groups() { return this.http.get<Group[]>('/api/groups'); }
  child(id: number) { return this.http.get<Child>(`/api/children/${id}`); }
  group(id: number) { return this.http.get<Group>(`/api/groups/${id}`); }

  saveChild(id: number | null, data: ChildInput) {
    return id === null
      ? this.http.post<Child>('/api/children', data)
      : this.http.put<Child>(`/api/children/${id}`, data);
  }

  saveGroup(id: number | null, data: GroupInput) {
    return id === null
      ? this.http.post<Group>('/api/groups', data)
      : this.http.put<Group>(`/api/groups/${id}`, data);
  }

  remove(kind: DirectoryKind, id: number) { return this.http.delete<void>(`/api/${kind}/${id}`); }

  childrenWithGroups() { return this.http.get<ChildWithGroup[]>('/api/reports/children-with-groups'); }
  roster(id: number) { return this.http.get<Roster>(`/api/reports/groups/${id}/roster`); }
  occupancy() { return this.http.get<Occupancy[]>('/api/reports/occupancy'); }
}

export function errorMessage(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) return 'Не удалось выполнить запрос. Попробуйте ещё раз.';

  const body: unknown = error.error;
  if (typeof body === 'string' && body.trim() && !body.trimStart().startsWith('<')) return body;
  if (body && typeof body === 'object') {
    if ('message' in body && typeof body.message === 'string') return body.message;
    if ('detail' in body && typeof body.detail === 'string') return body.detail;
    if ('errors' in body) return 'Проверьте заполнение полей и допустимый диапазон значений.';
  }

  switch (error.status) {
    case 0: case 502: case 504: return 'Сервер недоступен. Проверьте, запущен ли API.';
    case 401: return 'Для продолжения войдите в систему.';
    case 403: return 'У вашей учётной записи нет доступа к этой операции.';
    case 404: return 'Запись не найдена.';
    default: return `Не удалось выполнить запрос (HTTP ${error.status}).`;
  }
}

export function ageAt(birthDate: string, today = new Date()): number {
  const [year, month, day] = birthDate.split('-').map(Number);
  const anniversaryDay = Math.min(day, new Date(today.getFullYear(), month, 0).getDate());
  const anniversary = new Date(today.getFullYear(), month - 1, anniversaryDay);
  return today.getFullYear() - year - Number(today < anniversary);
}

export function localDate() {
  const date = new Date();
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${date.getFullYear()}-${month}-${day}`;
}

export function displayDate(date: string) { return date.split('-').reverse().join('.'); }

export function initials(name: string) {
  return name.trim().split(/\s+/).slice(0, 2).map(part => part[0]).join('').toLocaleUpperCase('ru');
}
