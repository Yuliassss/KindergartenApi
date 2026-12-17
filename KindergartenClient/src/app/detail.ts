import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize, map, Observable, switchMap } from 'rxjs';
import { ageAt, Api, Auth, Child, DirectoryKind, displayDate, errorMessage, Group, initials } from './api';
import { Icon } from './icon';

@Component({ imports: [RouterLink, Icon], templateUrl: './detail.html' })
export class Detail {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  readonly auth = inject(Auth);
  readonly kind: DirectoryKind = this.route.snapshot.data['kind'];
  readonly id = Number(this.route.snapshot.paramMap.get('id'));
  readonly record = signal<{ child?: Child; group: Group } | null>(null);
  readonly error = signal('');
  readonly deleteError = signal('');
  readonly confirming = signal(false);
  readonly deleting = signal(false);
  readonly ageAt = ageAt;
  readonly displayDate = displayDate;
  readonly initials = initials;

  constructor() {
    const request: Observable<{ child?: Child; group: Group }> = this.kind === 'children'
      ? this.api.child(this.id).pipe(switchMap(child => this.api.group(child.groupId).pipe(map(group => ({ child, group })))))
      : this.api.group(this.id).pipe(map(group => ({ group })));
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: record => this.record.set(record), error: error => this.error.set(errorMessage(error)),
    });
  }

  remove() {
    if (!this.confirming() || this.deleting() || this.auth.session()?.role !== 'Admin') return;
    this.deleting.set(true);
    this.deleteError.set('');
    this.api.remove(this.kind, this.id).pipe(
      takeUntilDestroyed(this.destroyRef), finalize(() => this.deleting.set(false)),
    ).subscribe({
      next: () => void this.router.navigate(['/', this.kind]),
      error: error => this.deleteError.set(errorMessage(error)),
    });
  }
}
