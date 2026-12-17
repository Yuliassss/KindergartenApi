import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize, forkJoin, Observable, of } from 'rxjs';
import { ageAt, Api, Auth, Child, DirectoryKind, errorMessage, Group, localDate } from './api';
import { Icon } from './icon';

const nameField = () => new FormControl('', {
  nonNullable: true, validators: [Validators.required, Validators.pattern(/\S/), Validators.maxLength(100)],
});

const numberField = (value: number, min: number, max: number) => new FormControl<number | null>(value, {
  validators: [Validators.required, Validators.min(min), Validators.max(max), Validators.pattern(/^\d+$/)],
});

@Component({ imports: [ReactiveFormsModule, RouterLink, Icon], templateUrl: './editor.html' })
export class Editor {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  readonly auth = inject(Auth);
  readonly kind: DirectoryKind = this.route.snapshot.data['kind'];
  readonly isChildren = this.kind === 'children';
  readonly id = this.route.snapshot.paramMap.has('id') ? Number(this.route.snapshot.paramMap.get('id')) : null;
  readonly back = this.id === null ? ['/', this.kind] : ['/', this.kind, this.id];
  readonly title = this.isChildren
    ? this.id === null ? 'Добавить ребёнка' : 'Редактировать воспитанника'
    : this.id === null ? 'Добавить группу' : 'Редактировать группу';
  readonly today = localDate();
  readonly groups = signal<Group[]>([]);
  readonly loading = signal(this.isChildren || this.id !== null);
  readonly loadError = signal('');
  readonly error = signal('');
  readonly saving = signal(false);

  readonly childForm = new FormGroup({
    name: nameField(),
    birthDate: new FormControl('', { nonNullable: true, validators: [Validators.required, control => {
      return control.value && control.value > this.today ? { futureDate: true } : null;
    }] }),
    groupId: new FormControl<number | null>(null, Validators.required),
  }, { validators: control => {
    const { birthDate, groupId } = control.value;
    const group = this.groups().find(item => item.id === groupId);
    if (!birthDate || !group || control.get('birthDate')?.invalid) return null;
    const age = ageAt(birthDate);
    return age < group.minAge || age > group.maxAge ? { placementAge: true } : null;
  } });

  readonly groupForm = new FormGroup({
    name: nameField(),
    minAge: numberField(3, 3, 7),
    maxAge: numberField(7, 3, 7),
    capacity: numberField(12, 1, 100),
  }, { validators: control => {
    const { minAge, maxAge } = control.value;
    return minAge !== null && maxAge !== null && minAge > maxAge ? { ageOrder: true } : null;
  } });

  constructor() {
    if (this.isChildren) {
      forkJoin({ groups: this.api.groups(), child: this.id === null ? of(null) : this.api.child(this.id) }).pipe(
        takeUntilDestroyed(this.destroyRef), finalize(() => this.loading.set(false)),
      ).subscribe({
        next: ({ groups, child }) => {
          this.groups.set(groups);
          if (child) this.childForm.patchValue(child);
        },
        error: error => this.loadError.set(errorMessage(error)),
      });
    } else if (this.id !== null) {
      this.api.group(this.id).pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.loading.set(false)))
        .subscribe({ next: group => this.groupForm.patchValue(group), error: error => this.loadError.set(errorMessage(error)) });
    }
  }

  invalid(control: AbstractControl) { return control.invalid && control.touched; }

  nameError(control: AbstractControl) {
    if (!this.invalid(control)) return '';
    return control.hasError('maxlength') ? 'Не более 100 символов.' : 'Заполните это поле.';
  }

  submit() {
    if (this.saving() || this.auth.session()?.role !== 'Admin') return;
    if (this.isChildren) {
      this.childForm.markAllAsTouched();
      const { name, birthDate, groupId } = this.childForm.getRawValue();
      if (this.childForm.invalid || groupId === null) return;
      this.save(this.api.saveChild(this.id, { name: name.trim(), birthDate, groupId }));
    } else {
      this.groupForm.markAllAsTouched();
      const { name, minAge, maxAge, capacity } = this.groupForm.getRawValue();
      if (this.groupForm.invalid || minAge === null || maxAge === null || capacity === null) return;
      this.save(this.api.saveGroup(this.id, { name: name.trim(), minAge, maxAge, capacity }));
    }
  }

  private save(request: Observable<Child | Group>) {
    this.error.set('');
    this.saving.set(true);
    request.pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.saving.set(false))).subscribe({
      next: record => void this.router.navigate(['/', this.kind, record.id], { replaceUrl: true }),
      error: error => this.error.set(errorMessage(error)),
    });
  }
}
