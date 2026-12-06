// Mirrors ProductVariant.NormalizeColor and NormalizeSize, the format of SKUs and model codes,
// SkuSuggestion and SizeOrder in the API. Nothing keeps the two in sync automatically.

export const SKU_MAX_LENGTH = 30;
export const MODEL_CODE_MAX_LENGTH = 50;

/** Upper case letters without accents and digits, in groups separated by single hyphens. */
const CODE_PATTERN = /^[A-Z0-9]+(-[A-Z0-9]+)*$/;

const LETTER_SIZES = ['PP', 'P', 'M', 'G', 'GG', 'XG', 'XGG', 'EG', 'EGG'];

/** Offered in every grid, before any product of the store uses them. */
export const COMMON_SIZES = ['PP', 'P', 'M', 'G', 'GG'];

function collapse(value: string): string {
  return value.trim().replace(/\s+/g, ' ');
}

/** "AZUL  marinho" becomes "Azul marinho". */
export function normalizeColor(color: string): string {
  const lower = collapse(color).toLowerCase();
  return lower.charAt(0).toUpperCase() + lower.slice(1);
}

/** "gg" becomes "GG". */
export function normalizeSize(size: string): string {
  return collapse(size).toUpperCase();
}

/** " bl001 " becomes "BL001". */
export function normalizeModelCode(modelCode: string): string {
  return modelCode.trim().toUpperCase();
}

export function isValidModelCode(modelCode: string): boolean {
  return modelCode.length <= MODEL_CODE_MAX_LENGTH && CODE_PATTERN.test(modelCode);
}

export function isValidSku(sku: string): boolean {
  return sku.length <= SKU_MAX_LENGTH && CODE_PATTERN.test(sku);
}

/** Letter sizes from the smallest up, then numeric sizes in ascending order, then the rest. */
export function compareSizes(a: string, b: string): number {
  const rank = (size: string): [number, number, string] => {
    const letter = LETTER_SIZES.indexOf(size);
    if (letter >= 0) {
      return [0, letter, size];
    }
    const number = Number(size.replace(',', '.'));
    return Number.isFinite(number) && size.trim() !== '' ? [1, number, size] : [2, 0, size];
  };

  const [groupA, valueA, textA] = rank(a);
  const [groupB, valueB, textB] = rank(b);

  return groupA - groupB || valueA - valueB || textA.localeCompare(textB, 'pt-BR');
}

/** Upper case without accents, split on anything that is not a letter or a digit. */
function words(text: string): string[] {
  return text
    .normalize('NFD')
    .replace(/[̀-ͯ]/g, '')
    .toUpperCase()
    .split(/[^A-Z0-9]+/)
    .filter((word) => word.length > 0);
}

/** Three letters of a single word, or two of the first word and the initial of each other one. */
function colorCode(color: string): string {
  const [first = '', ...others] = words(color);
  return others.length === 0
    ? first.slice(0, 3)
    : (first.slice(0, 2) + others.map((word) => word[0]).join('')).slice(0, 4);
}

function cut(text: string, maxLength: number): string {
  return text.length <= maxLength ? text : text.slice(0, maxLength).replace(/-+$/, '');
}

/**
 * The model code, a short code for the color and the size, joined by hyphens. A long model code is
 * shortened, so the SKU always fits. The spec file has examples.
 */
export function suggestSku(modelCode: string, color: string, size: string): string {
  const colorAndSize = [colorCode(color), words(size).join('')]
    .filter((part) => part.length > 0)
    .join('-');
  const code = words(modelCode).join('-');

  if (colorAndSize.length === 0) {
    return cut(code, SKU_MAX_LENGTH);
  }

  const shortCode = cut(code, SKU_MAX_LENGTH - colorAndSize.length - 1);
  return shortCode.length === 0 ? colorAndSize : `${shortCode}-${colorAndSize}`;
}

/** The SKU followed by a counter, for when the plain one is taken. Number 1 is the SKU itself. */
export function numberedSku(sku: string, number: number): string {
  if (number <= 1) {
    return sku;
  }

  const counter = `-${number}`;
  return cut(sku, SKU_MAX_LENGTH - counter.length) + counter;
}

/** The SKU itself, or its first numbered form that is not taken. */
export function uniqueSku(sku: string, taken: ReadonlySet<string>): string {
  let number = 1;
  while (taken.has(numberedSku(sku, number))) {
    number++;
  }
  return numberedSku(sku, number);
}
