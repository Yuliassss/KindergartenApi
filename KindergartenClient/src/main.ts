import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { bootstrapApplication } from '@angular/platform-browser';
import { provideRouter, Route, Routes, withInMemoryScrolling } from '@angular/router';
import { authorizeApi, DirectoryKind, requireSession } from './app/api';
import { Detail } from './app/detail';
import { Directory } from './app/directory';
import { Editor } from './app/editor';
import { Login } from './app/login';
import { Reports } from './app/reports';
import { Shell } from './app/shell';

function directoryRoutes(kind: DirectoryKind, title: string): Routes {
  const list: Route = { path: kind, component: Directory, title, data: { kind } };
  const editor: Route = {
    component: Editor, title, data: { kind }, canActivate: [(_, state) => requireSession(state.url, true)],
  };
  return [list,
    { ...editor, path: `${kind}/new`, title: `Добавление · ${title}` },
    { ...editor, path: `${kind}/:id/edit`, title: `Редактирование · ${title}` },
    { path: `${kind}/:id`, component: Detail, title: `Карточка · ${title}`, data: { kind } },
  ];
}

const reports: Route = { component: Reports, canActivate: [(_, state) => requireSession(state.url)] };
const routes: Routes = [
  { path: '', redirectTo: 'children', pathMatch: 'full' },
  ...directoryRoutes('children', 'Воспитанники'),
  ...directoryRoutes('groups', 'Группы'),
  { path: 'login', component: Login, title: 'Вход' },
  { path: 'reports', redirectTo: 'reports/occupancy', pathMatch: 'full' },
  { ...reports, path: 'reports/occupancy', title: 'Заполняемость', data: { report: 'occupancy' } },
  { ...reports, path: 'reports/children-with-groups', title: 'Дети и группы', data: { report: 'children' } },
  { ...reports, path: 'reports/roster', title: 'Состав группы', data: { report: 'roster' } },
  { path: '**', redirectTo: 'children' },
];

void bootstrapApplication(Shell, {
  providers: [
    provideRouter(routes, withInMemoryScrolling({ scrollPositionRestoration: 'enabled' })),
    provideHttpClient(withInterceptors([authorizeApi])),
  ],
});
