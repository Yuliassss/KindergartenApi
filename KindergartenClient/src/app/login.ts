import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { Auth, errorMessage } from './api';
import { Icon } from './icon';

@Component({ imports: [ReactiveFormsModule, RouterLink, Icon], templateUrl: './login.html' })
export class Login {
  private readonly auth = inject(Auth);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  readonly form = new FormGroup({
    username: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.pattern(/\S/)] }),
    password: new FormControl('', { nonNullable: true, validators: Validators.required }),
  });
  readonly saving = signal(false);
  readonly error = signal('');

  submit() {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.saving()) return;

    this.error.set('');
    this.saving.set(true);
    const { username, password } = this.form.getRawValue();
    this.auth.signIn(username.trim(), password).pipe(
      takeUntilDestroyed(this.destroyRef), finalize(() => this.saving.set(false)),
    ).subscribe({
      next: () => {
        const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl') ?? '';
        void this.router.navigateByUrl(/^\/(children|groups|reports)([/?]|$)/.test(returnUrl) ? returnUrl : '/children', { replaceUrl: true });
      },
      error: error => this.error.set(errorMessage(error)),
    });
  }
}
