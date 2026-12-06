import { CurrencyPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, FormControl, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ButtonDirective } from 'primeng/button';
import { Checkbox } from 'primeng/checkbox';
import { Message } from 'primeng/message';
import { Select } from 'primeng/select';
import { TableModule } from 'primeng/table';
import { Tag } from 'primeng/tag';

import { extractErrorMessage } from '../../core/auth/error-utils';
import {
  ImportField,
  ImportMapping,
  ImportPreview,
  ImportResult,
  ProductImportService,
} from './product-import.service';

type Step = 'file' | 'mapping' | 'preview' | 'done';
type MappingKey = Exclude<keyof ImportMapping, 'variationPairs'>;

interface FieldDescription {
  field: ImportField;
  key: MappingKey;
  label: string;
  required: boolean;
  rule: string;
}

/** The fields of the layout, with the rules the API applies to each one. */
export const IMPORT_FIELDS: FieldDescription[] = [
  {
    field: 'ModelCode',
    key: 'modelCode',
    label: 'Código do modelo',
    required: true,
    rule: 'Letras sem acento, números e hífen, até 50 caracteres. Agrupa as cores e os tamanhos de um produto e não pode já existir na loja.',
  },
  {
    field: 'Name',
    key: 'name',
    label: 'Nome',
    required: true,
    rule: 'Até 100 caracteres. Nas outras linhas do mesmo modelo pode ficar em branco.',
  },
  {
    field: 'Category',
    key: 'category',
    label: 'Categoria',
    required: true,
    rule: 'Uma categoria que a loja ainda não tem é criada ao importar.',
  },
  { field: 'Color', key: 'color', label: 'Cor', required: true, rule: 'Até 30 caracteres.' },
  { field: 'Size', key: 'size', label: 'Tamanho', required: true, rule: 'Até 10 caracteres.' },
  {
    field: 'Sku',
    key: 'sku',
    label: 'SKU',
    required: false,
    rule: 'Em branco, é gerado a partir do código do modelo, da cor e do tamanho.',
  },
  {
    field: 'Price',
    key: 'price',
    label: 'Preço',
    required: true,
    rule: 'Como 89,90 ou 1.234,56. Vale para todas as cores e tamanhos do modelo.',
  },
  {
    field: 'Quantity',
    key: 'quantity',
    label: 'Quantidade inicial',
    required: false,
    rule: 'Número inteiro de 0 a 9.999. Em branco, a variante começa com saldo zero.',
  },
];

/** "A" for the first column, "Z" for the 26th, then "AA", as spreadsheets name them. */
export function columnLetter(index: number): string {
  let letter = '';
  for (let rest = index + 1; rest > 0; rest = Math.floor((rest - 1) / 26)) {
    letter = String.fromCharCode(65 + ((rest - 1) % 26)) + letter;
  }
  return letter;
}

/**
 * Imports new products from a spreadsheet saved as CSV: /produtos/importar. Nothing is saved until
 * the preview has no errors and the administrator confirms.
 */
@Component({
  selector: 'app-product-import',
  imports: [
    CurrencyPipe,
    ReactiveFormsModule,
    RouterLink,
    ButtonDirective,
    Checkbox,
    Message,
    Select,
    TableModule,
    Tag,
  ],
  templateUrl: './product-import.html',
})
export class ProductImport {
  private readonly importService = inject(ProductImportService);
  private readonly fb = inject(FormBuilder);

  protected readonly fields = IMPORT_FIELDS;

  protected readonly step = signal<Step>('file');
  protected readonly file = signal<File | null>(null);
  protected readonly preview = signal<ImportPreview | null>(null);
  protected readonly result = signal<ImportResult | null>(null);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly onlyErrors = new FormControl(false, { nonNullable: true });
  private readonly onlyErrorsValue = toSignal(this.onlyErrors.valueChanges, {
    initialValue: false,
  });

  protected readonly mappingForm = this.fb.group({
    modelCode: [null as number | null],
    name: [null as number | null],
    category: [null as number | null],
    color: [null as number | null],
    size: [null as number | null],
    sku: [null as number | null],
    price: [null as number | null],
    quantity: [null as number | null],
    variationPairs: [false],
  });

  protected readonly columnOptions = computed(() =>
    (this.preview()?.headers ?? []).map((header, index) => ({
      label: `${columnLetter(index)}: ${header || '(sem título)'}`,
      value: index,
    })),
  );

  protected readonly visibleLines = computed(() => {
    const lines = this.preview()?.lines ?? [];
    return this.onlyErrorsValue() ? lines.filter((line) => line.errors.length > 0) : lines;
  });

  protected readonly canConfirm = computed(() => {
    const summary = this.preview()?.summary;
    return !!summary && summary.errorLineCount === 0 && summary.validLineCount > 0;
  });

  protected readonly missingLabels = computed(() =>
    (this.preview()?.missingFields ?? []).map(
      (field) => this.fields.find((description) => description.field === field)!.label,
    ),
  );

  protected downloadTemplate(): void {
    this.importService.template().subscribe({
      next: (blob) => {
        const url = URL.createObjectURL(blob);
        const link = document.createElement('a');
        link.href = url;
        link.download = 'modelo-importacao-produtos.csv';
        link.click();
        URL.revokeObjectURL(url);
      },
      error: (error: unknown) => this.error.set(extractErrorMessage(error)),
    });
  }

  protected chooseFile(input: HTMLInputElement): void {
    const file = input.files?.[0];
    input.value = '';
    if (!file) {
      return;
    }

    this.file.set(file);
    this.runPreview(null);
  }

  protected reviewColumns(): void {
    this.fillMappingForm();
    this.step.set('mapping');
  }

  protected applyMapping(): void {
    this.runPreview(this.mappingFromForm());
  }

  protected confirm(): void {
    const file = this.file();
    const preview = this.preview();
    if (!file || !preview || !this.canConfirm()) {
      return;
    }

    this.busy.set(true);
    this.error.set(null);

    this.importService.confirm(file, preview.mapping).subscribe({
      next: (result) => {
        this.busy.set(false);
        this.result.set(result);
        this.step.set('done');
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.error.set(extractErrorMessage(error));
      },
    });
  }

  protected restart(): void {
    this.file.set(null);
    this.preview.set(null);
    this.result.set(null);
    this.error.set(null);
    this.onlyErrors.setValue(false);
    this.step.set('file');
  }

  private runPreview(mapping: ImportMapping | null): void {
    const file = this.file();
    if (!file) {
      return;
    }

    this.busy.set(true);
    this.error.set(null);

    this.importService.preview(file, mapping).subscribe({
      next: (preview) => {
        this.busy.set(false);
        this.preview.set(preview);
        this.onlyErrors.setValue(false);
        if (preview.missingFields.length > 0) {
          this.fillMappingForm();
          this.step.set('mapping');
        } else {
          this.step.set('preview');
        }
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.error.set(extractErrorMessage(error));
      },
    });
  }

  private fillMappingForm(): void {
    const mapping = this.preview()?.mapping;
    if (mapping) {
      this.mappingForm.setValue(mapping);
    }
  }

  private mappingFromForm(): ImportMapping {
    const value = this.mappingForm.getRawValue();
    return {
      modelCode: value.modelCode,
      name: value.name,
      category: value.category,
      color: value.variationPairs ? null : value.color,
      size: value.variationPairs ? null : value.size,
      sku: value.sku,
      price: value.price,
      quantity: value.quantity,
      variationPairs: value.variationPairs ?? false,
    };
  }
}
