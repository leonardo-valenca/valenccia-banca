import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';

import { columnLetter, ProductImport } from './product-import';
import { ImportLine, ImportPreview, ProductImportService } from './product-import.service';

describe('ProductImport', () => {
  const file = new File(['conteúdo'], 'planilha.csv', { type: 'text/csv' });

  const validLine: ImportLine = {
    lineNumber: 2,
    modelCode: 'BL001',
    productName: 'Blusa',
    categoryName: 'Blusas',
    isNewCategory: true,
    color: 'Preta',
    size: 'P',
    sku: 'BL001-PRE-P',
    isSkuGenerated: true,
    price: 89.9,
    quantity: 3,
    errors: [],
  };

  const completePreview: ImportPreview = {
    fileName: 'planilha.csv',
    encoding: 'UTF-8',
    delimiter: ';',
    headers: [
      'Código do modelo',
      'Nome',
      'Categoria',
      'Cor',
      'Tamanho',
      'SKU',
      'Preço',
      'Quantidade inicial',
    ],
    variationPairsAvailable: false,
    mapping: {
      modelCode: 0,
      name: 1,
      category: 2,
      color: 3,
      size: 4,
      sku: 5,
      price: 6,
      quantity: 7,
      variationPairs: false,
    },
    missingFields: [],
    lines: [validLine],
    summary: {
      lineCount: 1,
      validLineCount: 1,
      errorLineCount: 0,
      productCount: 1,
      variantCount: 1,
      pieceCount: 3,
      generatedSkuCount: 1,
      newCategories: ['Blusas'],
    },
  };

  let fixture: ComponentFixture<ProductImport>;
  let component: ProductImport;
  let importService: {
    preview: ReturnType<typeof vi.fn>;
    confirm: ReturnType<typeof vi.fn>;
    template: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    importService = {
      preview: vi.fn(() => of(completePreview)),
      confirm: vi.fn(() =>
        of({
          importId: 'i1',
          productCount: 1,
          variantCount: 1,
          pieceCount: 3,
          newCategories: ['Blusas'],
        }),
      ),
      template: vi.fn(() => of(new Blob(['x']))),
    };

    TestBed.configureTestingModule({
      imports: [ProductImport],
      providers: [provideRouter([]), { provide: ProductImportService, useValue: importService }],
    });

    fixture = TestBed.createComponent(ProductImport);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  function choose(chosen: File): void {
    component['chooseFile']({
      files: [chosen],
      value: 'C:\\fakepath\\planilha.csv',
    } as unknown as HTMLInputElement);
  }

  function text(): string {
    return (fixture.nativeElement as HTMLElement).textContent?.replace(/\s+/g, ' ') ?? '';
  }

  it('goes straight to the preview when every column was found, and confirms with that mapping', async () => {
    choose(file);
    await fixture.whenStable();

    expect(importService.preview).toHaveBeenCalledWith(file, null);
    expect(component['step']()).toBe('preview');
    expect(text()).toContain('Categorias novas, criadas ao importar: Blusas.');

    component['confirm']();
    await fixture.whenStable();

    expect(importService.confirm).toHaveBeenCalledWith(file, completePreview.mapping);
    expect(component['step']()).toBe('done');
    expect(text()).toContain('1 produto, 1 variante e 3 peças em estoque.');
  });

  it('asks for the columns it could not match, then previews with the ones chosen', async () => {
    importService.preview.mockReturnValueOnce(
      of({
        ...completePreview,
        mapping: { ...completePreview.mapping, name: null },
        missingFields: ['Name'],
        lines: [],
        summary: null,
      }),
    );

    choose(file);
    await fixture.whenStable();
    expect(component['step']()).toBe('mapping');
    expect(text()).toContain('Não encontramos pelo título: Nome.');

    component['mappingForm'].controls.name.setValue(1);
    component['applyMapping']();

    expect(importService.preview).toHaveBeenLastCalledWith(file, {
      ...completePreview.mapping,
      name: 1,
    });
    expect(component['step']()).toBe('preview');
  });

  it('keeps the confirmation disabled while a line has errors, and can show only those lines', async () => {
    const lineWithError: ImportLine = {
      ...validLine,
      lineNumber: 3,
      sku: 'BL-1',
      isSkuGenerated: false,
      errors: ['O SKU BL-1 aparece mais de uma vez na planilha (linhas 3, 4).'],
    };
    importService.preview.mockReturnValue(
      of({
        ...completePreview,
        lines: [validLine, lineWithError],
        summary: { ...completePreview.summary!, lineCount: 2, errorLineCount: 1 },
      }),
    );

    choose(file);
    await fixture.whenStable();

    const confirmButton = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll<HTMLButtonElement>('button'),
    ).find((button) => button.textContent?.trim() === 'Confirmar importação')!;
    expect(confirmButton.disabled).toBe(true);
    expect(text()).toContain('Corrija as linhas com erro na planilha e envie o arquivo de novo.');

    component['onlyErrors'].setValue(true);
    expect(component['visibleLines']().map((line) => line.lineNumber)).toEqual([3]);

    component['confirm']();
    expect(importService.confirm).not.toHaveBeenCalled();
  });

  it('shows why the server refused the file', async () => {
    importService.preview.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: { errors: { 'Import.FileNameInvalid': ['Use um arquivo com extensão .csv.'] } },
          }),
      ),
    );

    choose(new File(['x'], 'planilha.xlsx'));
    await fixture.whenStable();

    expect(component['step']()).toBe('file');
    expect(text()).toContain('Use um arquivo com extensão .csv.');
  });

  it('names columns the way spreadsheets do', () => {
    expect([0, 1, 25, 26, 27, 51, 52].map(columnLetter)).toEqual([
      'A',
      'B',
      'Z',
      'AA',
      'AB',
      'AZ',
      'BA',
    ]);
  });
});
