import { Component, computed, input, signal } from '@angular/core';
import { ButtonDirective } from 'primeng/button';
import { InputText } from 'primeng/inputtext';

import { NewVariant, VariantIdentity } from './products.service';
import {
  COMMON_SIZES,
  compareSizes,
  isValidSku,
  normalizeColor,
  normalizeSize,
  suggestSku,
  uniqueSku,
} from './variant-text';

export interface VariantDraft extends NewVariant {
  key: string;
  skuError: string | null;
  stockError: string | null;
}

const MAX_INITIAL_STOCK = 9999;

function comboKey(color: string, size: string): string {
  return `${color}|${size}`;
}

function distinct(values: string[]): string[] {
  return [...new Set(values)];
}

/** An empty field means no initial stock. */
function parseInitialStock(text: string | undefined): { value: number; error: string | null } {
  const trimmed = (text ?? '').trim();
  if (trimmed === '') {
    return { value: 0, error: null };
  }

  const value = Number(trimmed);
  return /^\d+$/.test(trimmed) && value <= MAX_INITIAL_STOCK
    ? { value, error: null }
    : { value: 0, error: 'Use um número inteiro de 0 a 9.999.' };
}

/**
 * Builds the variants of a product as a grid: every chosen color with every chosen size, each with
 * a suggested SKU that can be changed and an optional initial stock. Combinations the product
 * already has are left out.
 */
@Component({
  selector: 'app-variant-grid',
  imports: [ButtonDirective, InputText],
  templateUrl: './variant-grid.html',
})
export class VariantGrid {
  readonly modelCode = input('');
  readonly knownColors = input<string[]>([]);
  readonly knownSizes = input<string[]>([]);
  readonly existingVariants = input<VariantIdentity[]>([]);

  private readonly typedColors = signal<string[]>([]);
  private readonly typedSizes = signal<string[]>([]);
  private readonly selectedColors = signal<ReadonlySet<string>>(new Set());
  private readonly selectedSizes = signal<ReadonlySet<string>>(new Set());
  private readonly skuOverrides = signal<ReadonlyMap<string, string>>(new Map());
  private readonly initialStocks = signal<ReadonlyMap<string, string>>(new Map());
  private readonly removedCombos = signal<ReadonlySet<string>>(new Set());

  protected readonly colorOptions = computed(() =>
    distinct([...this.knownColors(), ...this.typedColors()]).sort((a, b) =>
      a.localeCompare(b, 'pt-BR'),
    ),
  );

  protected readonly sizeOptions = computed(() =>
    distinct([...COMMON_SIZES, ...this.knownSizes(), ...this.typedSizes()]).sort(compareSizes),
  );

  readonly rows = computed<VariantDraft[]>(() => {
    const existing = this.existingVariants();
    const existingCombos = new Set(
      existing.map((variant) => comboKey(variant.color, variant.size)),
    );
    const overrides = this.skuOverrides();
    const stocks = this.initialStocks();
    const removed = this.removedCombos();

    // SKUs typed by hand are reserved first, so no suggestion takes one of them.
    const taken = new Set([
      ...existing.map((variant) => variant.sku),
      ...[...overrides.values()].map((sku) => sku.trim().toUpperCase()),
    ]);

    const drafts: Omit<VariantDraft, 'skuError' | 'initialStock' | 'stockError'>[] = [];
    for (const color of this.colorOptions().filter((c) => this.selectedColors().has(c))) {
      for (const size of this.sizeOptions().filter((s) => this.selectedSizes().has(s))) {
        const key = comboKey(color, size);
        if (existingCombos.has(key) || removed.has(key)) {
          continue;
        }

        const override = overrides.get(key);
        const sku =
          override !== undefined
            ? override.trim().toUpperCase()
            : uniqueSku(suggestSku(this.modelCode(), color, size), taken);
        taken.add(sku);
        drafts.push({ key, color, size, sku });
      }
    }

    const skuCounts = new Map<string, number>();
    for (const sku of [...existing.map((variant) => variant.sku), ...drafts.map((d) => d.sku)]) {
      skuCounts.set(sku, (skuCounts.get(sku) ?? 0) + 1);
    }

    return drafts.map((draft) => {
      const stock = parseInitialStock(stocks.get(draft.key));
      return {
        ...draft,
        initialStock: stock.value,
        stockError: stock.error,
        skuError: !draft.sku
          ? 'Informe o SKU.'
          : !isValidSku(draft.sku)
            ? 'Use letras sem acento e números, separados por hífen, com até 30 caracteres.'
            : (skuCounts.get(draft.sku) ?? 0) > 1
              ? 'SKU repetido.'
              : null,
      };
    });
  });

  readonly valid = computed(() =>
    this.rows().every((row) => row.skuError === null && row.stockError === null),
  );

  /** The text typed for a SKU, so the field keeps exactly what the user is writing. */
  protected skuInput(row: VariantDraft): string {
    return this.skuOverrides().get(row.key) ?? row.sku;
  }

  protected stockInput(row: VariantDraft): string {
    return this.initialStocks().get(row.key) ?? '';
  }

  protected isColorSelected(color: string): boolean {
    return this.selectedColors().has(color);
  }

  protected isSizeSelected(size: string): boolean {
    return this.selectedSizes().has(size);
  }

  protected toggleColor(color: string): void {
    this.selectedColors.update((selected) => this.toggle(selected, color));
    this.restoreCombosWith((key) => key.startsWith(`${color}|`));
  }

  protected toggleSize(size: string): void {
    this.selectedSizes.update((selected) => this.toggle(selected, size));
    this.restoreCombosWith((key) => key.endsWith(`|${size}`));
  }

  protected addColor(input: HTMLInputElement): void {
    const color = normalizeColor(input.value);
    input.value = '';
    if (!color) {
      return;
    }

    this.typedColors.update((colors) => distinct([...colors, color]));
    this.selectedColors.update((selected) => new Set([...selected, color]));
  }

  protected addSize(input: HTMLInputElement): void {
    const size = normalizeSize(input.value);
    input.value = '';
    if (!size) {
      return;
    }

    this.typedSizes.update((sizes) => distinct([...sizes, size]));
    this.selectedSizes.update((selected) => new Set([...selected, size]));
  }

  protected setSku(key: string, value: string): void {
    this.skuOverrides.update((overrides) => new Map(overrides).set(key, value));
  }

  protected setInitialStock(key: string, value: string): void {
    this.initialStocks.update((stocks) => new Map(stocks).set(key, value));
  }

  protected removeRow(key: string): void {
    this.removedCombos.update((removed) => new Set([...removed, key]));
  }

  reset(): void {
    this.typedColors.set([]);
    this.typedSizes.set([]);
    this.selectedColors.set(new Set());
    this.selectedSizes.set(new Set());
    this.skuOverrides.set(new Map());
    this.initialStocks.set(new Map());
    this.removedCombos.set(new Set());
  }

  private toggle(selected: ReadonlySet<string>, value: string): ReadonlySet<string> {
    const next = new Set(selected);
    if (!next.delete(value)) {
      next.add(value);
    }
    return next;
  }

  /** Choosing a color or size again brings back the combinations removed with it. */
  private restoreCombosWith(matches: (key: string) => boolean): void {
    this.removedCombos.update((removed) => new Set([...removed].filter((key) => !matches(key))));
  }
}
