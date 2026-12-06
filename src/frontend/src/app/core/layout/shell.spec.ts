import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { of } from 'rxjs';

import { AuthService } from '../auth/auth.service';
import { SessionUser, UserRole } from '../auth/models';
import { Shell } from './shell';

describe('Shell', () => {
  async function render(role: UserRole) {
    const user: SessionUser = {
      id: '1',
      email: 'maria@example.com',
      name: 'Maria Silva',
      role,
      storeName: 'Loja Centro',
    };
    const authService = {
      currentUser: signal(user),
      isAdministrator: signal(role === 'Administrator'),
      logout: vi.fn(() => of(void 0)),
    };

    TestBed.configureTestingModule({
      imports: [Shell],
      providers: [
        provideRouter([]),
        MessageService,
        ConfirmationService,
        { provide: AuthService, useValue: authService },
      ],
    });

    const fixture = TestBed.createComponent(Shell);
    await fixture.whenStable();

    const element = fixture.nativeElement as HTMLElement;
    const menuLinks = Array.from(
      element.querySelectorAll('nav[aria-label="Menu principal"] a'),
      (link) => link.textContent?.trim(),
    );

    return { fixture, element, menuLinks, authService };
  }

  it('shows the active store, the user and their role', async () => {
    const { element } = await render('Attendant');

    expect(element.querySelector('[data-testid="store-name"]')?.textContent).toContain(
      'Loja Centro',
    );
    expect(element.textContent).toContain('Maria Silva');
    expect(element.textContent).toContain('Atendente');
  });

  it('shows user and store management only to administrators', async () => {
    const { menuLinks } = await render('Administrator');

    expect(menuLinks).toEqual([
      'Visão geral',
      'Vendas',
      'Produtos',
      'Categorias',
      'Estoque',
      'Clientes',
      'Usuários',
      'Loja',
    ]);
  });

  it('shows sales, the catalog, the stock and the customers to attendants but hides user and store management', async () => {
    const { menuLinks } = await render('Attendant');

    expect(menuLinks).toEqual([
      'Visão geral',
      'Vendas',
      'Produtos',
      'Categorias',
      'Estoque',
      'Clientes',
    ]);
  });

  it('logs out and returns to the login page', async () => {
    const { fixture, authService } = await render('Attendant');
    const router = TestBed.inject(Router);
    vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);

    fixture.componentInstance['logout']();

    expect(authService.logout).toHaveBeenCalled();
    expect(router.navigateByUrl).toHaveBeenCalledWith('/login');
  });
});
