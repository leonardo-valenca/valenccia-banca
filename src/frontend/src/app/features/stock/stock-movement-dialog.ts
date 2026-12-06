import { Component, computed, inject, input, model, output, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonDirective } from 'primeng/button';
import { Dialog } from 'primeng/dialog';
import { InputNumber } from 'primeng/inputnumber';
import { Message } from 'primeng/message';
import { SelectButton } from 'primeng/selectbutton';
import { Textarea } from 'primeng/textarea';

import { extractErrorMessage } from '../../core/auth/error-utils';
import { StockChange, StockService } from './stock.service';

export type MovementKind = 'entry' | 'adjustment';

/** The variant a movement is recorded for, with the balance the screen shows for it. */
export interface StockTarget {
  variantId: string;
  productName: string;
  color: string;
  size: string;
  sku: string;
  stockQuantity: number;
}

type Direction = 'add' | 'remove';

const MAX_QUANTITY = 9999;
const REASON_MAX_LENGTH = 200;

/**
 * Records an entry or an adjustment for one variant. The dialog shows the balance the movement
 * will leave, which is the confirmation the requirements ask for before an adjustment.
 */
@Component({
  selector: 'app-stock-movement-dialog',
  imports: [
    ReactiveFormsModule,
    ButtonDirective,
    Dialog,
    InputNumber,
    Message,
    SelectButton,
    Textarea,
  ],
  templateUrl: './stock-movement-dialog.html',
})
export class StockMovementDialog {
  private readonly fb = inject(FormBuilder);
  private readonly stockService = inject(StockService);

  readonly target = input<StockTarget | null>(null);
  readonly kind = input<MovementKind>('entry');
  readonly visible = model(false);
  readonly recorded = output<StockChange>();

  protected readonly directionOptions: { label: string; value: Direction }[] = [
    { label: 'Retirar', value: 'remove' },
    { label: 'Acrescentar', value: 'add' },
  ];

  protected readonly reasonMaxLength = REASON_MAX_LENGTH;
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly form = this.fb.group({
    direction: ['remove' as Direction, { nonNullable: true }],
    quantity: [
      null as number | null,
      [Validators.required, Validators.min(1), Validators.max(MAX_QUANTITY)],
    ],
    reason: [
      '',
      [Validators.required, Validators.pattern(/\S/), Validators.maxLength(REASON_MAX_LENGTH)],
    ],
  });

  private readonly values = toSignal(this.form.valueChanges, {
    initialValue: this.form.getRawValue(),
  });

  /** Signed, as the API expects it. */
  protected readonly change = computed(() => {
    const quantity = this.values().quantity ?? 0;
    return this.kind() === 'adjustment' && this.values().direction === 'remove'
      ? -quantity
      : quantity;
  });

  protected readonly newBalance = computed(
    () => (this.target()?.stockQuantity ?? 0) + this.change(),
  );

  protected readonly header = computed(() =>
    this.kind() === 'entry' ? 'Registrar entrada' : 'Ajustar estoque',
  );

  /** Called when the dialog opens, so each movement starts from an empty form. */
  protected prepare(): void {
    this.error.set(null);
    this.form.reset({ direction: 'remove', quantity: null, reason: '' });

    // Disabled controls are left out of the validation.
    if (this.kind() === 'entry') {
      this.form.controls.direction.disable();
      this.form.controls.reason.disable();
    } else {
      this.form.controls.direction.enable();
      this.form.controls.reason.enable();
    }
  }

  protected isInvalid(control: 'quantity' | 'reason'): boolean {
    const field = this.form.controls[control];
    return field.invalid && field.touched;
  }

  protected submit(): void {
    const target = this.target();
    if (!target || this.form.invalid || this.newBalance() < 0) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.error.set(null);

    const request =
      this.kind() === 'entry'
        ? this.stockService.recordEntry(target.variantId, this.change())
        : this.stockService.recordAdjustment(
            target.variantId,
            this.change(),
            this.form.controls.reason.value?.trim() ?? '',
          );

    request.subscribe({
      next: (change) => {
        this.saving.set(false);
        this.visible.set(false);
        this.recorded.emit(change);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.error.set(extractErrorMessage(error));
      },
    });
  }
}
