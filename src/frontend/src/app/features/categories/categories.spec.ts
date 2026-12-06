import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Confirmation, ConfirmationService, MessageService } from 'primeng/api';
import { of, throwError } from 'rxjs';

import { AuthService } from '../../core/auth/auth.service';
import { Categories } from './categories';
import { CategoriesService, Category } from './categories.service';

describe('Categories', () => {
  const shirts: Category = { id: 'shirts', name: 'Camisetas', isActive: true };
  const dresses: Category = { id: 'dresses', name: 'Vestidos', isActive: false };

  let fixture: ComponentFixture<Categories>;
  let component: Categories;
  let categoriesService: {
    list: ReturnType<typeof vi.fn>;
    create: ReturnType<typeof vi.fn>;
    rename: ReturnType<typeof vi.fn>;
    setActive: ReturnType<typeof vi.fn>;
  };
  let confirmationService: ConfirmationService;

  async function render(isAdministrator = true) {
    TestBed.configureTestingModule({
      imports: [Categories],
      providers: [
        MessageService,
        ConfirmationService,
        { provide: CategoriesService, useValue: categoriesService },
        { provide: AuthService, useValue: { isAdministrator: signal(isAdministrator) } },
      ],
    });

    confirmationService = TestBed.inject(ConfirmationService);
    fixture = TestBed.createComponent(Categories);
    component = fixture.componentInstance;
    await fixture.whenStable();
  }

  beforeEach(() => {
    categoriesService = {
      list: vi.fn(() => of([shirts, dresses])),
      create: vi.fn(() => of({ id: 'new', name: 'Blusas', isActive: true })),
      rename: vi.fn(() => of(void 0)),
      setActive: vi.fn(() => of(void 0)),
    };
  });

  it('lists the categories with their status', async () => {
    await render();

    const text = (fixture.nativeElement as HTMLElement).textContent;
    expect(text).toContain('Camisetas');
    expect(text).toContain('Ativa');
    expect(text).toContain('Inativa');
    expect(text).toContain('Nova categoria');
    expect(text).toContain('Renomear');
  });

  it('shows the categories to an attendant without the actions that change them', async () => {
    await render(false);

    const text = (fixture.nativeElement as HTMLElement).textContent;
    expect(text).toContain('Camisetas');
    expect(text).not.toContain('Nova categoria');
    expect(text).not.toContain('Renomear');
    expect((fixture.nativeElement as HTMLElement).querySelectorAll('tbody button')).toHaveLength(0);
  });

  it('creates a category and reloads the list', async () => {
    await render();
    component['openCreateDialog']();
    component['form'].setValue({ name: 'Blusas' });

    component['submit']();

    expect(categoriesService.create).toHaveBeenCalledWith('Blusas');
    expect(component['dialogVisible']()).toBe(false);
    expect(categoriesService.list).toHaveBeenCalledTimes(2);
  });

  it('renames the category the dialog was opened for', async () => {
    await render();
    component['openRenameDialog'](shirts);
    expect(component['form'].getRawValue().name).toBe('Camisetas');
    component['form'].setValue({ name: 'Camisetas e regatas' });

    component['submit']();

    expect(categoriesService.rename).toHaveBeenCalledWith('shirts', 'Camisetas e regatas');
  });

  it('keeps the dialog open with the server message when the name is taken', async () => {
    categoriesService.create.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: {
              errors: { 'Category.NameAlreadyInUse': ['Já existe uma categoria com este nome.'] },
            },
          }),
      ),
    );
    await render();
    component['openCreateDialog']();
    component['form'].setValue({ name: 'Camisetas' });

    component['submit']();

    expect(component['formError']()).toBe('Já existe uma categoria com este nome.');
    expect(component['dialogVisible']()).toBe(true);
  });

  it('asks before inactivating, but activates right away', async () => {
    await render();
    const confirm = vi
      .spyOn(confirmationService, 'confirm')
      .mockImplementation((confirmation: Confirmation) => {
        confirmation.accept?.();
        return confirmationService;
      });

    component['confirmStatusChange'](shirts);
    component['confirmStatusChange'](dresses);

    expect(confirm).toHaveBeenCalledTimes(1);
    expect(categoriesService.setActive).toHaveBeenCalledWith('shirts', false);
    expect(categoriesService.setActive).toHaveBeenCalledWith('dresses', true);
  });
});
