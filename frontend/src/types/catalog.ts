export interface PhoneBrandDto {
  id: number;
  name: string;
  slug: string;
  displayOrder: number;
  isActive: boolean;
  productCount: number;
}

export interface ProductCategoryDto {
  id: number;
  name: string;
  slug: string;
  isActive: boolean;
  productCount: number;
}

export interface ProductBrandSummaryDto {
  id: number;
  name: string;
  slug: string;
}

export interface AdminProductDto {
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
  createdAt: string;
  updatedAt: string;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export interface SaveProductPayload {
  code: string;
  name: string;
  categoryId: number;
  description?: string;
  specifications?: string;
  price: number;
  isActive: boolean;
  phoneBrandIds: number[];
}

export interface SavePhoneBrandPayload {
  name: string;
  displayOrder: number;
  isActive: boolean;
}

export interface SaveProductCategoryPayload {
  name: string;
  isActive: boolean;
}
