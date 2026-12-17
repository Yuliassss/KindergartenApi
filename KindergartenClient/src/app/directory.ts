import { Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { finalize, forkJoin } from 'rxjs';
import { ageAt, Api, Auth, Child, DirectoryKind, displayDate, errorMessage, Group, initials } from './api';
import { Icon } from './icon';

interface Column {
  label: string;
  key: 'name' | 'age' | 'birth' | 'group' | 'seats' | 'enrolled';
}

const childColumns: Column[] = [
  { label: 'Имя', key: 'name' }, { label: 'Группа', key: 'group' },
  { label: 'Возраст', key: 'age' }, { label: 'Дата рождения', key: 'birth' },
];
const groupColumns: Column[] = [
  { label: 'Название', key: 'name' }, { label: 'Возраст', key: 'age' },
  { label: 'Зачислено', key: 'enrolled' }, { label: 'Свободные места', key: 'seats' },
];
const collator = new Intl.Collator('ru', { sensitivity: 'base', numeric: true });

@Component({ imports: [Icon, RouterLink], templateUrl: './directory.html' })
export class Directory {
  private readonly api = inject(Api);
  private readonly destroyRef = inject(DestroyRef);
  readonly auth = inject(Auth);
  readonly kind: DirectoryKind = inject(ActivatedRoute).snapshot.data['kind'];
  readonly isChildren = this.kind === 'children';
  readonly columns = this.isChildren ? childColumns : groupColumns;
  readonly title = this.isChildren ? 'Воспитанники' : 'Группы';
  readonly addLabel = this.isChildren ? 'Добавить ребёнка' : 'Добавить группу';
  readonly view = signal<'table' | 'cards'>('table');
  readonly search = signal('');
  readonly filter = signal('');
  readonly sorting = signal<{ key: Column['key']; descending: boolean }>({ key: 'name', descending: false });
  readonly loading = signal(false);
  readonly error = signal('');
  readonly data = signal<{ children: Child[]; groups: Group[] }>({ children: [], groups: [] });
  readonly initials = initials;
  readonly displayDate = displayDate;

  readonly summary = computed(() => {
    const { children, groups } = this.data();
    const capacity = groups.reduce((total, group) => total + group.capacity, 0);
    return [
      { icon: 'children', label: 'Воспитанников', value: children.length, color: 'mint' },
      { icon: 'groups', label: 'Групп', value: groups.length, color: 'lilac' },
      { icon: 'seats', label: 'Свободных мест', value: capacity - children.length, color: 'peach' },
    ];
  });

  readonly rows = computed(() => {
    const { children, groups } = this.data();
    const counts = new Map<number, number>();
    for (const child of children) counts.set(child.groupId, (counts.get(child.groupId) ?? 0) + 1);

    const groupsById = new Map(groups.map(group => [group.id, group]));
    const query = this.search().trim().toLocaleLowerCase('ru');
    const filter = this.filter();
    const rows = this.isChildren
      ? children.filter(child => !filter || String(child.groupId) === filter).map(child => ({
          id: child.id, name: child.name, age: ageAt(child.birthDate), birth: child.birthDate,
          group: groupsById.get(child.groupId)?.name ?? '—', seats: 0, enrolled: 0, capacity: 0,
        }))
      : groups.map(group => {
          const enrolled = counts.get(group.id) ?? 0;
          return { id: group.id, name: group.name, age: group.minAge, maxAge: group.maxAge,
            birth: '', group: '', seats: group.capacity - enrolled, enrolled, capacity: group.capacity };
        }).filter(group => !filter || (filter === 'available' ? group.seats > 0 : group.seats <= 0));

    const { key, descending } = this.sorting();
    return rows.filter(row => row.name.toLocaleLowerCase('ru').includes(query)).sort((left, right) => {
      const a = left[key];
      const b = right[key];
      const order = typeof a === 'number' && typeof b === 'number' ? a - b : collator.compare(String(a), String(b));
      return descending ? -order : order;
    });
  });

  constructor() { this.load(); }

  load() {
    this.loading.set(true);
    this.error.set('');
    forkJoin({ children: this.api.children(), groups: this.api.groups() }).pipe(
      takeUntilDestroyed(this.destroyRef), finalize(() => this.loading.set(false)),
    ).subscribe({ next: data => this.data.set(data), error: error => this.error.set(errorMessage(error)) });
  }

  sortBy(key: Column['key']) {
    this.sorting.update(current => ({ key, descending: current.key === key && !current.descending }));
  }

  sortIcon(key: Column['key']) {
    const current = this.sorting();
    return current.key !== key ? 'sort' : current.descending ? 'down' : 'up';
  }

  sortState(key: Column['key']) {
    const current = this.sorting();
    return current.key !== key ? null : current.descending ? 'descending' : 'ascending';
  }

  reset() {
    this.search.set('');
    this.filter.set('');
  }
}
