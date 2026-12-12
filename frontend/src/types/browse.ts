import type { ProductBrandSummaryDto } from './catalog';

export interface CatalogCategoryOptionDto {
  id: number;
  name: string;
  slug: string;
  productCount: number;
}

export interface CatalogFilterOptionsDto {
  brands: ProductBrandSummaryDto[];
  categories: CatalogCategoryOptionDto[];
  minCatalogPrice: number;
  maxCatalogPrice: number;
}

export interface CatalogProductDto {
  id: string;
  categoryId: number;
  categoryName: string;
  code: string;
  name: string;
  description: string | null;
  specifications: string | null;
  price: number;
  isActive: boolean;
  primaryImageUrl: string | null;
  brands: ProductBrandSummaryDto[];
}

export type CatalogSortKey = 'newest' | 'price_asc' | 'price_desc' | 'name_asc' | 'code_asc';
