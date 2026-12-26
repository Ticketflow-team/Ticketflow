import { Music2, Palette, PenTool, Rocket, type LucideIcon } from 'lucide-react';
import type { Category } from '../data/events';

export type CategoryMeta = {
  name: Category;
  slug: string;
  icon: LucideIcon;
  blurb: string;
};

export const CATEGORY_META: Record<Category, CategoryMeta> = {
  Concerts: {
    name: 'Concerts',
    slug: 'concerts',
    icon: Music2,
    blurb: 'Gnawa nights, jazz cellars and open-air stages under Moroccan stars.',
  },
  Summits: {
    name: 'Summits',
    slug: 'summits',
    icon: Rocket,
    blurb: 'Sharp ideas, useful rooms and people who build from Casablanca to Rabat.',
  },
  Exhibitions: {
    name: 'Exhibitions',
    slug: 'exhibitions',
    icon: Palette,
    blurb: 'Colour, craft and heritage in the palaces, gardens and galleries of Morocco.',
  },
  Workshops: {
    name: 'Workshops',
    slug: 'workshops',
    icon: PenTool,
    blurb: 'Small groups, real practice and something handmade to take home.',
  },
};
