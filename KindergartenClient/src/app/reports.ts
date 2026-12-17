import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink, RouterLinkActive } from '@angular/router';
import { catchError, map, Observable, of, Subject, switchMap } from 'rxjs';
import { Api, Auth, ChildWithGroup, errorMessage, Group, Occupancy, Roster } from './api';

type Report = { children: ChildWithGroup[]; occupancy?: never; roster?: never }
  | { occupancy: Occupancy[]; children?: never; roster?: never }
  | { roster: Roster | null; children?: never; occupancy?: never };

@Component({ imports: [RouterLink, RouterLinkActive], templateUrl: './reports.html' })
export class Reports {
  private readonly api = inject(Api);
  private readonly route = inject(ActivatedRoute);
  private readonly requests = new Subject<Observable<Report>>();
  readonly auth = inject(Auth);
  readonly tab: 'children' | 'roster' | 'occupancy' = this.route.snapshot.data['report'];
  readonly links = [
    { path: '/reports/occupancy', label: 'Заполняемость' },
    { path: '/reports/children-with-groups', label: 'Дети и группы' },
    { path: '/reports/roster', label: 'Состав группы' },
  ];
  readonly groups = signal<Group[]>([]);
  readonly groupId = signal(Number(this.route.snapshot.queryParamMap.get('groupId')));
  readonly loading = signal(false);
  readonly error = signal('');
  readonly result = signal<Report | null>(null);

  constructor() {
    this.requests.pipe(
      switchMap(request => request.pipe(
        catchError(error => {
          this.error.set(errorMessage(error));
          return of(null);
        }),
      )),
      takeUntilDestroyed(inject(DestroyRef)),
    ).subscribe(data => {
      this.result.set(data);
      this.loading.set(false);
    });
    this.load();
  }

  load() {
    switch (this.tab) {
      case 'children': this.request(this.api.childrenWithGroups().pipe(map(children => ({ children })))); break;
      case 'occupancy': this.request(this.api.occupancy().pipe(map(occupancy => ({ occupancy })))); break;
      case 'roster':
        this.request(this.api.groups().pipe(switchMap(groups => {
          this.groups.set(groups);
          const id = groups.find(group => group.id === this.groupId())?.id ?? groups[0]?.id;
          if (id === undefined) return of({ roster: null });
          this.groupId.set(id);
          return this.api.roster(id).pipe(map(roster => ({ roster })));
        })));
        break;
    }
  }

  selectGroup(id: number) {
    this.groupId.set(id);
    this.request(this.api.roster(id).pipe(map(roster => ({ roster }))));
  }

  private request(request: Observable<Report>) {
    this.loading.set(true);
    this.error.set('');
    this.requests.next(request);
  }
}
