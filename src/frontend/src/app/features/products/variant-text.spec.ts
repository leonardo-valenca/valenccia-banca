import {
  compareSizes,
  isValidModelCode,
  isValidSku,
  normalizeColor,
  normalizeModelCode,
  normalizeSize,
  numberedSku,
  suggestSku,
  uniqueSku,
} from './variant-text';

describe('variant text', () => {
  it('normalizes colors, sizes and model codes the way the API stores them', () => {
    expect(normalizeColor('  AZUL   marinho ')).toBe('Azul marinho');
    expect(normalizeSize(' gg ')).toBe('GG');
    expect(normalizeModelCode(' bl001 ')).toBe('BL001');
  });

  // The API generates the same SKUs for variants sent without one. SkuSuggestionTests has these
  // examples too.
  it('suggests a SKU from the model code, a short color and the size', () => {
    expect(suggestSku('BL001', 'Preto', 'M')).toBe('BL001-PRE-M');
    expect(suggestSku('BL001', 'Azul marinho', 'GG')).toBe('BL001-AZM-GG');
    expect(suggestSku('CAL-LINHO', 'Off-white', '38')).toBe('CAL-LINHO-OFW-38');
    expect(suggestSku('BOLSA', 'Caramelo', 'Único')).toBe('BOLSA-CAR-UNICO');
    expect(suggestSku('BL001', 'Verde água claro', 'P')).toBe('BL001-VEAC-P');
    expect(suggestSku('BL001', '***', 'M')).toBe('BL001-M');
  });

  it('shortens a long model code so the SKU fits', () => {
    expect(suggestSku('VESTIDO-LONGO-ESTAMPADO-FLORAL-VERAO', 'Verde água', 'XGG')).toBe(
      'VESTIDO-LONGO-ESTAMPAD-VEA-XGG',
    );
    expect(suggestSku('VESTIDO-LONGO-ESTAMPADO-FLORAL', 'Preto', 'M')).toBe(
      'VESTIDO-LONGO-ESTAMPADO-PRE-M',
    );
    expect(isValidSku(suggestSku('A'.repeat(50), 'Verde água claro', 'EXTRAGRAND'))).toBe(true);
  });

  it('suggests a valid SKU while the model code is still being typed', () => {
    expect(suggestSku('', 'Preto', 'M')).toBe('PRE-M');
    expect(suggestSku(' bl 001 ', 'Preto', 'M')).toBe('BL-001-PRE-M');
  });

  it('adds a counter to a SKU that is already taken', () => {
    const taken = new Set(['BL001-VER-M', 'BL001-VER-M-2']);

    expect(uniqueSku('BL001-VER-M', taken)).toBe('BL001-VER-M-3');
    expect(uniqueSku('BL001-AZU-M', taken)).toBe('BL001-AZU-M');
    expect(numberedSku('BL001-VER-M', 13)).toBe('BL001-VER-M-13');
    expect(numberedSku('VESTIDO-LONGO-ESTAMPAD-VEA-XGG', 2)).toBe('VESTIDO-LONGO-ESTAMPAD-VEA-X-2');
  });

  it('rejects SKUs and model codes outside the format the API accepts', () => {
    expect(isValidSku('CAM BAS')).toBe(false);
    expect(isValidSku('CAMISÃO')).toBe(false);
    expect(isValidSku('CAM--BAS')).toBe(false);
    expect(isValidSku('A'.repeat(31))).toBe(false);

    expect(isValidModelCode('BL001')).toBe(true);
    expect(isValidModelCode('A'.repeat(50))).toBe(true);
    expect(isValidModelCode('A'.repeat(51))).toBe(false);
    expect(isValidModelCode('BL 001')).toBe(false);
    expect(isValidModelCode('bl001')).toBe(false);
    expect(isValidModelCode('')).toBe(false);
  });

  it('orders letter sizes first, then numbers, then the rest', () => {
    const sizes = ['ÚNICO', '38', 'GG', 'P', '36', 'M', 'G', 'PP'];

    expect([...sizes].sort(compareSizes)).toEqual(['PP', 'P', 'M', 'G', 'GG', '36', '38', 'ÚNICO']);
  });
});
