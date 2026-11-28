// Конверты ответов API (Domain/ApiResponse): Response<T> и PagedResponse<T>
export interface ApiEnvelope<T> {
  isSuccess: boolean;
  message: string;
  data: T | null;
  statusCode: number;
}

export interface PagedEnvelope<T> extends ApiEnvelope<T[]> {
  totalRecords: number;
  totalPages: number;
  pageNumber: number;
  pageSize: number;
}

export interface Paged<T> {
  items: T[];
  totalRecords: number;
  totalPages: number;
  pageNumber: number;
  pageSize: number;
}

export interface PageParams {
  pageNumber?: number;
  pageSize?: number;
}

export type QueryValue = string | number | boolean | null | undefined | (string | number)[];
export type QueryParams = Record<string, QueryValue>;
