import { ComponentFixture, TestBed } from '@angular/core/testing';

import { VariantGrid } from './variant-grid';

describe('VariantGrid', () => {
  let fixture: ComponentFixture<VariantGrid>;
  let grid: VariantGrid;

  beforeEach(() => {
    fixture = TestBed.createComponent(VariantGrid);
    grid = fixture.componentInstance;
    fixture.componentRef.setInput('modelCode', 'BL001');
    fixture.componentRef.setInput('knownColors', ['Preto', 'Branco']);
  });

  function typeInto(value: string): HTMLInputElement {
    const input = document.createElement('input');
    input.value = value;
    return input;
  }

  it('builds every chosen color with every chosen size, with suggested SKUs', () => {
    grid['toggleColor']('Preto');
    grid['toggleColor']('Branco');
    grid['toggleSize']('P');
    grid['toggleSize']('M');
    grid['toggleSize']('G');

    expect(grid.rows().map((row) => `${row.color} ${row.size} ${row.sku}`)).toEqual([
      'Branco P BL001-BRA-P',
      'Branco M BL001-BRA-M',
      'Branco G BL001-BRA-G',
      'Preto P BL001-PRE-P',
      'Preto M BL001-PRE-M',
      'Preto G BL001-PRE-G',
    ]);
    expect(grid.valid()).toBe(true);
  });

  it('normalizes a typed color and size and selects them', () => {
    grid['addColor'](typeInto('  AZUL marinho '));
    grid['addSize'](typeInto('gg'));

    expect(grid.rows().map((row) => row.sku)).toEqual(['BL001-AZM-GG']);
  });

  it('leaves out combinations the product already has and avoids their SKUs', () => {
    fixture.componentRef.setInput('existingVariants', [
      { color: 'Preto', size: 'M', sku: 'BL001-PRE-M' },
      { color: 'Preto', size: 'P', sku: 'BL001-PRE-G' },
    ]);
    grid['toggleColor']('Preto');
    grid['toggleSize']('M');
    grid['toggleSize']('G');

    expect(grid.rows().map((row) => `${row.size} ${row.sku}`)).toEqual(['G BL001-PRE-G-2']);
  });

  it('keeps a SKU typed by hand and flags one that is invalid or repeated', () => {
    grid['toggleColor']('Preto');
    grid['toggleSize']('P');
    grid['toggleSize']('M');
    const [small, medium] = grid.rows();

    grid['setSku'](small.key, 'pre p');
    expect(grid.rows()[0].skuError).toContain('letras sem acento');

    grid['setSku'](small.key, 'bl001-pre-m');
    grid['setSku'](medium.key, 'BL001-PRE-M');
    expect(grid.rows().map((row) => row.skuError)).toEqual(['SKU repetido.', 'SKU repetido.']);
    expect(grid.valid()).toBe(false);
  });

  it('sends the initial stock typed for each row, zero when left empty', () => {
    grid['toggleColor']('Preto');
    grid['toggleSize']('P');
    grid['toggleSize']('M');
    const [small, medium] = grid.rows();

    grid['setInitialStock'](small.key, ' 12 ');
    expect(grid.rows().map((row) => row.initialStock)).toEqual([12, 0]);
    expect(grid.valid()).toBe(true);

    grid['setInitialStock'](medium.key, '-1');
    expect(grid.rows()[1].stockError).toContain('0 a 9.999');
    grid['setInitialStock'](medium.key, '10000');
    expect(grid.rows()[1].stockError).toContain('0 a 9.999');
    expect(grid.valid()).toBe(false);
  });

  it('removes a single combination and brings it back when its size is chosen again', () => {
    grid['toggleColor']('Preto');
    grid['toggleSize']('P');
    grid['toggleSize']('M');

    grid['removeRow'](grid.rows()[0].key);
    expect(grid.rows().map((row) => row.size)).toEqual(['M']);

    grid['toggleSize']('P');
    grid['toggleSize']('P');
    expect(grid.rows().map((row) => row.size)).toEqual(['P', 'M']);
  });

  it('starts over after a reset', () => {
    grid['toggleColor']('Preto');
    grid['toggleSize']('P');

    grid.reset();

    expect(grid.rows()).toEqual([]);
  });
});
