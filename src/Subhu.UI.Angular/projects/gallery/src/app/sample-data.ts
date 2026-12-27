import type { SubhuOption } from '@subhu/ui-angular';

export interface Unit {
  id: number;
  name: string;
}

export const cities = ['Bergen', 'Bharatpur', 'Biratnagar', 'Birgunj', 'Kathmandu', 'Lalitpur', 'Pokhara'];

export const units: Unit[] = [
  { id: 1, name: 'Piece' },
  { id: 2, name: 'Box' },
  { id: 3, name: 'Kilogram' },
];

export const payments: SubhuOption<string>[] = [
  { value: 'cash', text: 'Cash' },
  { value: 'credit', text: 'Credit' },
  { value: 'card', text: 'Card', disabled: true },
];
