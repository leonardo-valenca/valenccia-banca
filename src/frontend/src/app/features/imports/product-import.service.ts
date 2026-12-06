import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

export type ImportField =
  'ModelCode' | 'Name' | 'Category' | 'Color' | 'Size' | 'Sku' | 'Price' | 'Quantity';

/**
 * The column of the file each field comes from, by position. With `variationPairs`, color and size
 * come from the Nuvemshop variation columns.
 */
export interface ImportMapping {
  modelCode: number | null;
  name: number | null;
  category: number | null;
  color: number | null;
  size: number | null;
  sku: number | null;
  price: number | null;
  quantity: number | null;
  variationPairs: boolean;
}

export interface ImportLine {
  lineNumber: number;
  modelCode: string | null;
  productName: string | null;
  categoryName: string | null;
  isNewCategory: boolean;
  color: string | null;
  size: string | null;
  sku: string | null;
  isSkuGenerated: boolean;
  price: number | null;
  quantity: number | null;
  errors: string[];
}

/** The counts cover the lines without errors. */
export interface ImportSummary {
  lineCount: number;
  validLineCount: number;
  errorLineCount: number;
  productCount: number;
  variantCount: number;
  pieceCount: number;
  generatedSkuCount: number;
  newCategories: string[];
}

/** `lines` is empty and `summary` null while a required field has no column. */
export interface ImportPreview {
  fileName: string;
  encoding: string;
  delimiter: string;
  headers: string[];
  variationPairsAvailable: boolean;
  mapping: ImportMapping;
  missingFields: ImportField[];
  lines: ImportLine[];
  summary: ImportSummary | null;
}

export interface ImportResult {
  importId: string;
  productCount: number;
  variantCount: number;
  pieceCount: number;
  newCategories: string[];
}

/** Nothing is kept between the preview and the confirmation: both send the file. */
@Injectable({ providedIn: 'root' })
export class ProductImportService {
  private readonly http = inject(HttpClient);

  /** Without a mapping, the server matches the columns by their headers. */
  preview(file: File, mapping: ImportMapping | null): Observable<ImportPreview> {
    return this.http.post<ImportPreview>('/api/imports/products/preview', this.form(file, mapping));
  }

  confirm(file: File, mapping: ImportMapping): Observable<ImportResult> {
    return this.http.post<ImportResult>('/api/imports/products', this.form(file, mapping));
  }

  template(): Observable<Blob> {
    return this.http.get('/api/imports/products/template', { responseType: 'blob' });
  }

  private form(file: File, mapping: ImportMapping | null): FormData {
    const form = new FormData();
    form.append('file', file, file.name);
    if (mapping) {
      form.append('mapping', JSON.stringify(mapping));
    }
    return form;
  }
}
