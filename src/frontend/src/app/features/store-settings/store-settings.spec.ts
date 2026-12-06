import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MessageService } from 'primeng/api';
import { of, throwError } from 'rxjs';

import { AuthService } from '../../core/auth/auth.service';
import { StoreSettings } from './store-settings';
import { StoreService } from './store.service';

describe('StoreSettings', () => {
  let component: StoreSettings;
  let storeService: {
    get: ReturnType<typeof vi.fn>;
    rename: ReturnType<typeof vi.fn>;
    changeLowStockThreshold: ReturnType<typeof vi.fn>;
  };
  let authService: {
    currentUser: ReturnType<typeof signal>;
    loadSession: ReturnType<typeof vi.fn>;
  };
  let messageService: MessageService;

  beforeEach(() => {
    storeService = {
      get: vi.fn(() => of({ name: 'Loja Centro', lowStockThreshold: 2 })),
      rename: vi.fn(() => of(void 0)),
      changeLowStockThreshold: vi.fn(() => of(void 0)),
    };
    authService = {
      currentUser: signal({ storeName: 'Loja Centro' }),
      loadSession: vi.fn(() => of({ storeName: 'Loja Bairro' })),
    };

    TestBed.configureTestingModule({
      imports: [StoreSettings],
      providers: [
        MessageService,
        { provide: StoreService, useValue: storeService },
        { provide: AuthService, useValue: authService },
      ],
    });

    messageService = TestBed.inject(MessageService);
    component = TestBed.createComponent(StoreSettings).componentInstance;
  });

  it('starts with the current store name', () => {
    expect(component['form'].getRawValue().name).toBe('Loja Centro');
  });

  it('does not submit an empty name', () => {
    component['form'].setValue({ name: '' });

    component['submit']();

    expect(storeService.rename).not.toHaveBeenCalled();
  });

  it('renames the store, reloads the session for the header and confirms', () => {
    const add = vi.spyOn(messageService, 'add');
    component['form'].setValue({ name: 'Loja Bairro' });

    component['submit']();

    expect(storeService.rename).toHaveBeenCalledWith('Loja Bairro');
    expect(authService.loadSession).toHaveBeenCalled();
    expect(add).toHaveBeenCalledWith(expect.objectContaining({ severity: 'success' }));
  });

  it('shows the server message when the rename is rejected', () => {
    storeService.rename.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: { errors: { 'Store.NameTooLong': ['O nome da loja é longo demais.'] } },
          }),
      ),
    );
    component['form'].setValue({ name: 'Loja Bairro' });

    component['submit']();

    expect(component['errorMessage']()).toBe('O nome da loja é longo demais.');
    expect(authService.loadSession).not.toHaveBeenCalled();
  });

  it('starts with the current low stock limit', () => {
    const form = component['thresholdForm'];

    expect(form.enabled).toBe(true);
    expect(form.getRawValue().lowStockThreshold).toBe(2);
    expect(form.pristine).toBe(true);
  });

  it('keeps the limit form disabled when the limit cannot be loaded, until a retry works', () => {
    storeService.get.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 500 })));

    component['loadThreshold']();

    expect(component['thresholdForm'].disabled).toBe(true);
    expect(component['thresholdLoadError']()).toBe(
      'Não foi possível carregar o limite de estoque baixo.',
    );

    storeService.get.mockReturnValue(of({ name: 'Loja Centro', lowStockThreshold: 3 }));
    component['loadThreshold']();

    expect(component['thresholdForm'].enabled).toBe(true);
    expect(component['thresholdForm'].getRawValue().lowStockThreshold).toBe(3);
    expect(component['thresholdLoadError']()).toBeNull();
  });

  it('does not submit a limit outside 0 to 999', () => {
    for (const value of [null, -1, 1000]) {
      component['thresholdForm'].setValue({ lowStockThreshold: value });

      component['submitThreshold']();
    }

    expect(storeService.changeLowStockThreshold).not.toHaveBeenCalled();
  });

  it('saves the limit, 0 included, and confirms', () => {
    const add = vi.spyOn(messageService, 'add');
    component['thresholdForm'].setValue({ lowStockThreshold: 0 });
    component['thresholdForm'].markAsDirty();

    component['submitThreshold']();

    expect(storeService.changeLowStockThreshold).toHaveBeenCalledWith(0);
    expect(component['thresholdForm'].pristine).toBe(true);
    expect(add).toHaveBeenCalledWith(expect.objectContaining({ severity: 'success' }));
  });

  it('shows the server message when the limit is rejected', () => {
    storeService.changeLowStockThreshold.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: { errors: { LowStockThreshold: ['Informe um limite de 0 a 999 peças.'] } },
          }),
      ),
    );
    component['thresholdForm'].setValue({ lowStockThreshold: 5 });

    component['submitThreshold']();

    expect(component['thresholdErrorMessage']()).toBe('Informe um limite de 0 a 999 peças.');
  });
});
