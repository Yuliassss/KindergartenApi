import { Component, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { Auth } from './api';
import { Icon } from './icon';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, Icon],
  templateUrl: './shell.html',
})
export class Shell {
  readonly auth = inject(Auth);
  private readonly router = inject(Router);

  signOut() {
    this.auth.signOut();
    void this.router.navigate(['/children']);
  }
}
