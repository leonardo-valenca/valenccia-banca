import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';

import { MovementKind, StockMovementDialog, StockTarget } from './stock-movement-dialog';
import { StockChange, StockService } from './stock.service';

describe('StockMovementDialog', () => {
  const target: StockTarget = {
    variantId: 'v1',
    productName: 'Camiseta Básica',
    color: 'Preto',
    size: 'M',
    sku: 'CAMBAS-PRE-M',
    stockQuantity: 3,
  };

  let fixture: ComponentFixture<StockMovementDialog>;
  let dialog: StockMovementDialog;
  let stockService: {
    recordEntry: ReturnType<typeof vi.fn>;
    recordAdjustment: ReturnType<typeof vi.fn>;
  };
  let recorded: StockChange[];

  function open(kind: MovementKind): void {
    fixture.componentRef.setInput('target', target);
    fixture.componentRef.setInput('kind', kind);
    dialog.visible.set(true);
    dialog['prepare']();
  }

  beforeEach(() => {
    stockService = {
      recordEntry: vi.fn(() => of({ movementId: 'm1', variantId: 'v1', stockQuantity: 8 })),
      recordAdjustment: vi.fn(() => of({ movementId: 'm2', variantId: 'v1', stockQuantity: 1 })),
    };

    TestBed.configureTestingModule({
      imports: [StockMovementDialog],
      providers: [{ provide: StockService, useValue: stockService }],
    });

    fixture = TestBed.createComponent(StockMovementDialog);
    dialog = fixture.componentInstance;
    recorded = [];
    dialog.recorded.subscribe((change) => recorded.push(change));
  });

  it('records an entry, reports the new balance and closes', () => {
    open('entry');
    dialog['form'].controls.quantity.setValue(5);

    expect(dialog['newBalance']()).toBe(8);
    dialog['submit']();

    expect(stockService.recordEntry).toHaveBeenCalledWith('v1', 5);
    expect(recorded).toEqual([{ movementId: 'm1', variantId: 'v1', stockQuantity: 8 }]);
    expect(dialog.visible()).toBe(false);
  });

  it('sends a removal as a negative adjustment with the trimmed reason', () => {
    open('adjustment');
    dialog['form'].patchValue({ direction: 'remove', quantity: 2, reason: '  Peça com defeito ' });

    expect(dialog['newBalance']()).toBe(1);
    dialog['submit']();

    expect(stockService.recordAdjustment).toHaveBeenCalledWith('v1', -2, 'Peça com defeito');
  });

  it('sends an addition as a positive adjustment', () => {
    open('adjustment');
    dialog['form'].patchValue({ direction: 'add', quantity: 2, reason: 'Contagem de inventário' });

    dialog['submit']();

    expect(stockService.recordAdjustment).toHaveBeenCalledWith('v1', 2, 'Contagem de inventário');
  });

  it('asks for the reason of an adjustment', () => {
    open('adjustment');
    dialog['form'].patchValue({ quantity: 1, reason: '   ' });

    dialog['submit']();

    expect(stockService.recordAdjustment).not.toHaveBeenCalled();
    expect(dialog['isInvalid']('reason')).toBe(true);
  });

  it('does not let a removal take the balance below zero', () => {
    open('adjustment');
    dialog['form'].patchValue({ direction: 'remove', quantity: 4, reason: 'Contagem' });

    expect(dialog['newBalance']()).toBe(-1);
    dialog['submit']();

    expect(stockService.recordAdjustment).not.toHaveBeenCalled();
  });

  it('keeps the dialog open with the message of the API when it refuses', () => {
    stockService.recordAdjustment.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: {
              errors: {
                'Stock.NotEnoughStock': [
                  'O saldo de CAMBAS-PRE-M é 1. A operação deixaria o estoque negativo.',
                ],
              },
            },
          }),
      ),
    );
    open('adjustment');
    dialog['form'].patchValue({ quantity: 2, reason: 'Contagem' });

    dialog['submit']();

    expect(dialog['error']()).toContain('deixaria o estoque negativo');
    expect(dialog.visible()).toBe(true);
    expect(recorded).toEqual([]);
  });

  it('starts every movement from an empty form', () => {
    open('adjustment');
    dialog['form'].patchValue({ quantity: 2, reason: 'Contagem' });

    open('entry');

    expect(dialog['form'].getRawValue()).toEqual({
      direction: 'remove',
      quantity: null,
      reason: '',
    });
    expect(dialog['form'].controls.reason.disabled).toBe(true);
  });
});
