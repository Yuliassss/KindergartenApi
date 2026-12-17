import { Component, input } from '@angular/core';

@Component({
  selector: 'app-icon',
  template: `<svg aria-hidden="true"><use [attr.href]="'icons.svg#' + name()"/></svg>`,
  styles: `:host { display: inline-flex; flex: 0 0 auto; width: 1.2em; height: 1.2em; }
    svg { width: 100%; height: 100%; fill: none; stroke: currentColor; stroke-width: 1.7;
      stroke-linecap: round; stroke-linejoin: round; }`,
})
export class Icon {
  readonly name = input.required<string>();
}
