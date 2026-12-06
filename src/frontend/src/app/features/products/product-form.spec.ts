import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Confirmation, ConfirmationService, MessageService } from 'primeng/api';
import { of, throwError } from 'rxjs';

import { AuthService } from '../../core/auth/auth.service';
import { CategoriesService, Category } from '../categories/categories.service';
import { ProductForm } from './product-form';
import { Product, ProductsService } from './products.service';
import { VariantGrid } from './variant-grid';

describe('ProductForm', () => {
  const shirts: Category = { id: 'shirts', name: 'Camisetas', isActive: true };

  const product: Product = {
    id: 'p1',
    categoryId: 'shirts',
    modelCode: 'CAM001',
    name: 'Camiseta Básica',
    description: null,
    price: 79.9,
    isActive: true,
    createdAtUtc: '2026-11-09T12:00:00Z',
    variants: [
      {
        id: 'v1',
        color: 'Preto',
        size: 'M',
        sku: 'CAMBAS-PRE-M',
        isActive: true,
        stockQuantity: 4,
      },
    ],
  };

  let categories: Category[];
  let isAdministrator: boolean;
  let productsService: Record<string, ReturnType<typeof vi.fn>>;
  let router: Router;
  let harness: RouterTestingHarness;

  async function open(url: string): Promise<ProductForm> {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          { path: 'produtos/novo', component: ProductForm },
          { path: 'produtos/:id', component: ProductForm },
        ]),
        MessageService,
        ConfirmationService,
        { provide: ProductsService, useValue: productsService },
        { provide: CategoriesService, useValue: { list: () => of(categories) } },
        { provide: AuthService, useValue: { isAdministrator: signal(isAdministrator) } },
      ],
    });

    harness = await RouterTestingHarness.create();
    const component = await harness.navigateByUrl(url, ProductForm);
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
    await harness.fixture.whenStable();
    return component;
  }

  function grid(): VariantGrid {
    return harness.fixture.debugElement.query(By.directive(VariantGrid)).componentInstance;
  }

  beforeEach(() => {
    isAdministrator = true;
    categories = [shirts, { id: 'old', name: 'Coleção antiga', isActive: false }];
    productsService = {
      variantValues: vi.fn(() => of({ colors: ['Preto', 'Branco'], sizes: ['P', 'M'] })),
      get: vi.fn(() => of(product)),
      create: vi.fn((fields, variants) => of({ ...product, ...fields, id: 'new-id', variants })),
      update: vi.fn(() => of(void 0)),
      addVariants: vi.fn(() =>
        of({
          ...product,
          variants: [
            ...product.variants,
            {
              id: 'v2',
              color: 'Preto',
              size: 'G',
              sku: 'CAMBAS-PRE-G',
              isActive: true,
              stockQuantity: 0,
            },
          ],
        }),
      ),
      delete: vi.fn(() => of(void 0)),
    };
  });

  it('asks for a category first when the store has no active one', async () => {
    categories = [{ id: 'old', name: 'Coleção antiga', isActive: false }];

    await open('/produtos/novo');

    expect(harness.routeNativeElement?.textContent).toContain(
      'Cadastre uma categoria antes de criar produtos.',
    );
  });

  it('offers only active categories for a new product', async () => {
    const component = await open('/produtos/novo');

    expect(component['categoryOptions']()).toEqual([{ label: 'Camisetas', value: 'shirts' }]);
  });

  it('does not save a product without the required fields', async () => {
    const component = await open('/produtos/novo');

    component['save']();

    expect(productsService['create']).not.toHaveBeenCalled();
  });

  it('creates the product with the variants of the grid and opens it', async () => {
    const component = await open('/produtos/novo');
    component['form'].setValue({
      modelCode: ' bl001 ',
      name: 'Camiseta Básica',
      categoryId: 'shirts',
      price: 79.9,
      description: '  ',
    });
    harness.detectChanges();
    grid()['toggleColor']('Preto');
    grid()['toggleSize']('P');
    grid()['toggleSize']('M');
    grid()['setInitialStock'](grid().rows()[0].key, '5');

    component['save']();

    expect(productsService['create']).toHaveBeenCalledWith(
      {
        modelCode: 'BL001',
        name: 'Camiseta Básica',
        categoryId: 'shirts',
        price: 79.9,
        description: null,
      },
      [
        { color: 'Preto', size: 'P', sku: 'BL001-PRE-P', initialStock: 5 },
        { color: 'Preto', size: 'M', sku: 'BL001-PRE-M', initialStock: 0 },
      ],
    );
    expect(router.navigate).toHaveBeenCalledWith(['/produtos', 'new-id']);
  });

  it('does not save a model code outside the format the API accepts', async () => {
    const component = await open('/produtos/novo');
    component['form'].setValue({
      modelCode: 'BL 001',
      name: 'Camiseta Básica',
      categoryId: 'shirts',
      price: 79.9,
      description: '',
    });

    component['save']();

    expect(component['form'].controls.modelCode.hasError('modelCodeFormat')).toBe(true);
    expect(productsService['create']).not.toHaveBeenCalled();
  });

  it('loads an existing product into the form and saves the changes', async () => {
    const component = await open('/produtos/p1');
    expect(component['form'].getRawValue()).toEqual({
      modelCode: 'CAM001',
      name: 'Camiseta Básica',
      categoryId: 'shirts',
      price: 79.9,
      description: '',
    });

    component['form'].controls.price.setValue(89.9);
    component['save']();

    expect(productsService['update']).toHaveBeenCalledWith('p1', {
      name: 'Camiseta Básica',
      categoryId: 'shirts',
      price: 89.9,
      description: null,
    });
    expect(component['product']()?.price).toBe(89.9);
    expect(component['form'].controls.modelCode.disabled).toBe(true);
  });

  it('shows the product to an attendant without the actions that change it', async () => {
    isAdministrator = false;

    const component = await open('/produtos/p1');

    const page = harness.routeNativeElement as HTMLElement;
    expect(component['form'].disabled).toBe(true);
    expect(harness.fixture.debugElement.query(By.directive(VariantGrid))).toBeNull();
    expect(page.textContent).toContain('CAMBAS-PRE-M');
    expect(page.textContent).toContain('Histórico');
    const buttons = Array.from(page.querySelectorAll('button'), (button) =>
      button.textContent?.trim(),
    );
    expect(buttons).not.toContain('Excluir');
    expect(buttons).not.toContain('Inativar');
    expect(buttons).not.toContain('Salvar alterações');
  });

  it('shows the balance of each variant', async () => {
    await open('/produtos/p1');

    const row = harness.routeNativeElement?.querySelector('tbody tr');
    expect(row?.textContent).toMatch(/CAMBAS-PRE-M\s*4/);
  });

  it('keeps offering the inactive category the product is already in', async () => {
    productsService['get'].mockReturnValue(of({ ...product, categoryId: 'old' }));

    const component = await open('/produtos/p1');

    expect(component['categoryOptions']()).toContainEqual({
      label: 'Coleção antiga (inativa)',
      value: 'old',
    });
  });

  it('adds the variants of the grid that the product does not have yet', async () => {
    const component = await open('/produtos/p1');
    grid()['toggleColor']('Preto');
    grid()['toggleSize']('M');
    grid()['toggleSize']('G');

    component['addVariants']();

    expect(productsService['addVariants']).toHaveBeenCalledWith('p1', [
      { color: 'Preto', size: 'G', sku: 'CAM001-PRE-G', initialStock: 0 },
    ]);
    expect(component['product']()?.variants.length).toBe(2);
    expect(grid().rows()).toEqual([]);
  });

  it('deletes the product after confirmation and returns to the list', async () => {
    const component = await open('/produtos/p1');
    vi.spyOn(TestBed.inject(ConfirmationService), 'confirm').mockImplementation(
      (confirmation: Confirmation) => {
        confirmation.accept?.();
        return TestBed.inject(ConfirmationService);
      },
    );

    component['confirmDeleteProduct'](product);

    expect(productsService['delete']).toHaveBeenCalledWith('p1');
    expect(router.navigateByUrl).toHaveBeenCalledWith('/produtos');
  });

  it('says the product was not found when the API answers 404', async () => {
    productsService['get'].mockReturnValue(
      throwError(() => new HttpErrorResponse({ status: 404 })),
    );

    const component = await open('/produtos/other-store-product');

    expect(component['loadError']()).toBe('Produto não encontrado.');
  });
});
