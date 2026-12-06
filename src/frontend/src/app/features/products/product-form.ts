import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  AbstractControl,
  FormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { ButtonDirective } from 'primeng/button';
import { InputNumber } from 'primeng/inputnumber';
import { InputText } from 'primeng/inputtext';
import { Message } from 'primeng/message';
import { Select } from 'primeng/select';
import { TableModule } from 'primeng/table';
import { Tag } from 'primeng/tag';
import { Textarea } from 'primeng/textarea';
import { catchError, EMPTY, forkJoin, of } from 'rxjs';

import { AuthService } from '../../core/auth/auth.service';
import { extractErrorMessage } from '../../core/auth/error-utils';
import { CategoriesService, Category } from '../categories/categories.service';
import {
  Product,
  ProductFields,
  ProductsService,
  ProductVariant,
  VariantValues,
} from './products.service';
import { VariantGrid } from './variant-grid';
import { isValidModelCode, MODEL_CODE_MAX_LENGTH, normalizeModelCode } from './variant-text';

function modelCodeFormat(control: AbstractControl<string | null>): ValidationErrors | null {
  const value = normalizeModelCode(control.value ?? '');
  return value === '' || isValidModelCode(value) ? null : { modelCodeFormat: true };
}

/**
 * Creates a product with its grid of variants, or edits one: /produtos/novo or /produtos/:id.
 * Attendants see an existing product without the actions that change it.
 */
@Component({
  selector: 'app-product-form',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    ButtonDirective,
    InputNumber,
    InputText,
    Message,
    Select,
    TableModule,
    Tag,
    Textarea,
    VariantGrid,
  ],
  templateUrl: './product-form.html',
})
export class ProductForm {
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);
  private readonly productsService = inject(ProductsService);
  private readonly categoriesService = inject(CategoriesService);
  private readonly messageService = inject(MessageService);
  private readonly confirmationService = inject(ConfirmationService);

  private readonly productId = inject(ActivatedRoute).snapshot.paramMap.get('id');
  protected readonly isNew = this.productId === null;
  protected readonly canEdit = inject(AuthService).isAdministrator;

  protected readonly grid = viewChild(VariantGrid);

  protected readonly loading = signal(true);
  protected readonly loadError = signal<string | null>(null);
  protected readonly product = signal<Product | null>(null);
  protected readonly categories = signal<Category[]>([]);
  protected readonly variantValues = signal<VariantValues>({ colors: [], sizes: [] });

  protected readonly saving = signal(false);
  protected readonly formError = signal<string | null>(null);
  protected readonly addingVariants = signal(false);
  protected readonly variantsError = signal<string | null>(null);

  protected readonly form = this.fb.group({
    modelCode: [
      '',
      [Validators.required, Validators.maxLength(MODEL_CODE_MAX_LENGTH), modelCodeFormat],
    ],
    name: ['', [Validators.required, Validators.maxLength(100)]],
    categoryId: [null as string | null, [Validators.required]],
    price: [
      null as number | null,
      [Validators.required, Validators.min(0.01), Validators.max(999999.99)],
    ],
    description: ['', [Validators.maxLength(500)]],
  });

  private readonly typedModelCode = toSignal(this.form.controls.modelCode.valueChanges, {
    initialValue: '',
  });

  /** The grid suggests SKUs from the saved model code, or from the one being typed. */
  protected readonly gridModelCode = computed(
    () => this.product()?.modelCode ?? normalizeModelCode(this.typedModelCode() ?? ''),
  );

  /** Active categories, plus the product's own one when it was inactivated afterwards. */
  protected readonly categoryOptions = computed(() =>
    this.categories()
      .filter((category) => category.isActive || category.id === this.product()?.categoryId)
      .map((category) => ({
        label: category.isActive ? category.name : `${category.name} (inativa)`,
        value: category.id,
      })),
  );

  protected readonly hasActiveCategory = computed(() =>
    this.categories().some((category) => category.isActive),
  );

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.loadError.set(null);

    forkJoin({
      categories: this.categoriesService.list(),
      variantValues: this.productsService.variantValues(),
      product: this.productId ? this.productsService.get(this.productId) : of(null),
    }).subscribe({
      next: ({ categories, variantValues, product }) => {
        this.categories.set(categories);
        this.variantValues.set(variantValues);
        if (product) {
          this.showProduct(product);
        }
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.loadError.set(
          error instanceof HttpErrorResponse && error.status === 404
            ? 'Produto não encontrado.'
            : extractErrorMessage(error, 'Não foi possível carregar o produto.'),
        );
        this.loading.set(false);
      },
    });
  }

  protected isInvalid(control: AbstractControl): boolean {
    return control.invalid && control.touched;
  }

  protected save(): void {
    const grid = this.grid();
    if (this.form.invalid || (this.isNew && grid && !grid.valid())) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.formError.set(null);

    if (this.isNew) {
      const variants = (grid?.rows() ?? []).map(({ color, size, sku, initialStock }) => ({
        color,
        size,
        sku,
        initialStock,
      }));
      const modelCode = normalizeModelCode(this.form.getRawValue().modelCode ?? '');
      this.productsService.create({ ...this.fields(), modelCode }, variants).subscribe({
        next: (product) => {
          this.saving.set(false);
          this.messageService.add({
            severity: 'success',
            summary: `Produto criado com ${product.variants.length} ${product.variants.length === 1 ? 'variante' : 'variantes'}.`,
          });
          this.router.navigate(['/produtos', product.id]);
        },
        error: (error: unknown) => this.failSave(error),
      });
      return;
    }

    const fields = this.fields();
    this.productsService.update(this.productId!, fields).subscribe({
      next: () => {
        this.saving.set(false);
        this.product.update((product) => (product ? { ...product, ...fields } : product));
        this.form.markAsPristine();
        this.messageService.add({ severity: 'success', summary: 'Alterações salvas.' });
      },
      error: (error: unknown) => this.failSave(error),
    });
  }

  protected addVariants(): void {
    const grid = this.grid();
    const product = this.product();
    if (!grid || !product || grid.rows().length === 0 || !grid.valid()) {
      return;
    }

    const variants = grid.rows().map(({ color, size, sku, initialStock }) => ({
      color,
      size,
      sku,
      initialStock,
    }));
    this.addingVariants.set(true);
    this.variantsError.set(null);

    this.productsService.addVariants(product.id, variants).subscribe({
      next: (updated) => {
        this.addingVariants.set(false);
        this.product.set(updated);
        grid.reset();
        this.refreshVariantValues();
        this.messageService.add({
          severity: 'success',
          summary: `${variants.length} ${variants.length === 1 ? 'variante adicionada' : 'variantes adicionadas'}.`,
        });
      },
      error: (error: unknown) => {
        this.addingVariants.set(false);
        this.variantsError.set(extractErrorMessage(error));
      },
    });
  }

  protected confirmProductStatus(product: Product): void {
    if (!product.isActive) {
      this.changeProductStatus(product, true);
      return;
    }

    this.confirmationService.confirm({
      header: 'Inativar produto',
      message: `${product.name} deixa de ser oferecido para venda, mas continua no histórico. Ele pode ser ativado de novo depois.`,
      acceptLabel: 'Inativar',
      rejectLabel: 'Cancelar',
      acceptButtonProps: { severity: 'danger' },
      rejectButtonProps: { severity: 'secondary', outlined: true },
      accept: () => this.changeProductStatus(product, false),
    });
  }

  protected confirmDeleteProduct(product: Product): void {
    this.confirmationService.confirm({
      header: 'Excluir produto',
      message: `${product.name} e suas variantes serão excluídos. Esta ação não pode ser desfeita.`,
      acceptLabel: 'Excluir',
      rejectLabel: 'Cancelar',
      acceptButtonProps: { severity: 'danger' },
      rejectButtonProps: { severity: 'secondary', outlined: true },
      accept: () =>
        this.productsService.delete(product.id).subscribe({
          next: () => {
            this.messageService.add({ severity: 'success', summary: `${product.name} excluído.` });
            this.router.navigateByUrl('/produtos');
          },
          error: (error: unknown) => this.showError(error),
        }),
    });
  }

  protected confirmVariantStatus(variant: ProductVariant): void {
    const product = this.product()!;
    if (!variant.isActive) {
      this.changeVariantStatus(product, variant, true);
      return;
    }

    this.confirmationService.confirm({
      header: 'Inativar variante',
      message: `${variant.color} ${variant.size} (${variant.sku}) deixa de ser oferecida para venda, mas continua no histórico.`,
      acceptLabel: 'Inativar',
      rejectLabel: 'Cancelar',
      acceptButtonProps: { severity: 'danger' },
      rejectButtonProps: { severity: 'secondary', outlined: true },
      accept: () => this.changeVariantStatus(product, variant, false),
    });
  }

  protected confirmDeleteVariant(variant: ProductVariant): void {
    const product = this.product()!;

    this.confirmationService.confirm({
      header: 'Excluir variante',
      message: `A variante ${variant.color} ${variant.size} (${variant.sku}) será excluída. Esta ação não pode ser desfeita.`,
      acceptLabel: 'Excluir',
      rejectLabel: 'Cancelar',
      acceptButtonProps: { severity: 'danger' },
      rejectButtonProps: { severity: 'secondary', outlined: true },
      accept: () =>
        this.productsService.deleteVariant(product.id, variant.id).subscribe({
          next: () => {
            this.product.update((current) =>
              current
                ? { ...current, variants: current.variants.filter((v) => v.id !== variant.id) }
                : current,
            );
            this.messageService.add({ severity: 'success', summary: 'Variante excluída.' });
          },
          error: (error: unknown) => this.showError(error),
        }),
    });
  }

  private showProduct(product: Product): void {
    this.product.set(product);
    this.form.setValue({
      modelCode: product.modelCode,
      name: product.name,
      categoryId: product.categoryId,
      price: product.price,
      description: product.description ?? '',
    });

    // The model code never changes after creation.
    this.form.controls.modelCode.disable();
    if (!this.canEdit()) {
      this.form.disable();
    }
  }

  private fields(): ProductFields {
    const { name, categoryId, price, description } = this.form.getRawValue();
    return {
      name: name ?? '',
      categoryId: categoryId!,
      price: price!,
      description: description?.trim() || null,
    };
  }

  private failSave(error: unknown): void {
    this.saving.set(false);
    this.formError.set(extractErrorMessage(error));
  }

  private changeProductStatus(product: Product, isActive: boolean): void {
    this.productsService.setActive(product.id, isActive).subscribe({
      next: () => {
        this.product.update((current) => (current ? { ...current, isActive } : current));
        this.messageService.add({
          severity: 'success',
          summary: `Produto ${isActive ? 'ativado' : 'inativado'}.`,
        });
      },
      error: (error: unknown) => this.showError(error),
    });
  }

  private changeVariantStatus(product: Product, variant: ProductVariant, isActive: boolean): void {
    this.productsService.setVariantActive(product.id, variant.id, isActive).subscribe({
      next: () => {
        this.product.update((current) =>
          current
            ? {
                ...current,
                variants: current.variants.map((v) =>
                  v.id === variant.id ? { ...v, isActive } : v,
                ),
              }
            : current,
        );
        this.messageService.add({
          severity: 'success',
          summary: `Variante ${isActive ? 'ativada' : 'inativada'}.`,
        });
      },
      error: (error: unknown) => this.showError(error),
    });
  }

  // On failure the grid keeps offering the values it already had, which is harmless.
  private refreshVariantValues(): void {
    this.productsService
      .variantValues()
      .pipe(catchError(() => EMPTY))
      .subscribe((values) => this.variantValues.set(values));
  }

  private showError(error: unknown): void {
    this.messageService.add({ severity: 'error', summary: extractErrorMessage(error) });
  }
}
