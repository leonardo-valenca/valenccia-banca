import { registerLocaleData } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import localePt from '@angular/common/locales/pt';
import { LOCALE_ID, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';

import { AuthService } from '../../core/auth/auth.service';
import { SessionUser } from '../../core/auth/models';
import { Home } from './home';
import { Overview, OverviewService } from './overview.service';

describe('Home', () => {
  const user: SessionUser = {
    id: '1',
    email: 'maria@example.com',
    name: 'Maria Silva',
    role: 'Attendant',
    storeName: 'Loja Centro',
  };

  function overview(changes: Partial<Overview['stock']> = {}): Overview {
    return {
      today: { saleCount: 1, pieceCount: 2, total: 159.8 },
      last7Days: { saleCount: 4, pieceCount: 9, total: 719.1 },
      last30Days: { saleCount: 12, pieceCount: 30, total: 2397 },
      bestSellingVariants: [
        {
          variantId: 'v1',
          productId: 'p1',
          productName: 'Camiseta Básica',
          color: 'Preto',
          size: 'M',
          sku: 'CAMBAS-PRE-M',
          quantity: 7,
        },
      ],
      stock: {
        variantCount: 40,
        pieceCount: 118,
        outOfStockCount: 1,
        lowStockThreshold: 2,
        lowStockCount: 2,
        lowStockVariants: [
          {
            variantId: 'v2',
            productId: 'p2',
            productName: 'Cinto Couro',
            color: 'Marrom',
            size: 'U',
            sku: 'CINCOU-MAR-U',
            stockQuantity: 0,
          },
          {
            variantId: 'v3',
            productId: 'p1',
            productName: 'Camiseta Básica',
            color: 'Branco',
            size: 'G',
            sku: 'CAMBAS-BRA-G',
            stockQuantity: 1,
          },
        ],
        ...changes,
      },
    };
  }

  let fixture: ComponentFixture<Home>;
  let overviewService: { get: ReturnType<typeof vi.fn> };

  async function render(
    result: Overview | HttpErrorResponse = overview(),
    isAdministrator = false,
  ) {
    overviewService = {
      get: vi.fn(() =>
        result instanceof HttpErrorResponse ? throwError(() => result) : of(result),
      ),
    };

    registerLocaleData(localePt);
    TestBed.configureTestingModule({
      imports: [Home],
      providers: [
        provideRouter([]),
        { provide: LOCALE_ID, useValue: 'pt-BR' },
        { provide: OverviewService, useValue: overviewService },
        {
          provide: AuthService,
          useValue: { currentUser: signal(user), isAdministrator: signal(isAdministrator) },
        },
      ],
    });

    fixture = TestBed.createComponent(Home);
    await fixture.whenStable();
  }

  function text(): string {
    return ((fixture.nativeElement as HTMLElement).textContent ?? '').replace(/\s+/g, ' ');
  }

  function section(testId: string): string {
    const element = (fixture.nativeElement as HTMLElement).querySelector(
      `[data-testid="${testId}"]`,
    );
    return (element?.textContent ?? '').replace(/\s+/g, ' ');
  }

  it('greets the user and names the active store', async () => {
    await render();

    expect(text()).toContain('Olá, Maria Silva');
    expect(text()).toContain('Loja Centro');
  });

  it('asks for the summary from the start of the local day', async () => {
    await render();

    const todayStart = overviewService.get.mock.calls[0][0] as Date;
    const now = new Date();
    expect(todayStart).toEqual(new Date(now.getFullYear(), now.getMonth(), now.getDate()));
  });

  it('shows the sales of today and of the last 7 and 30 days', async () => {
    await render();

    const sales = section('sales-summary');
    expect(sales).toMatch(/Hoje\s*R\$\s*159,80\s*1 venda, 2 peças/);
    expect(sales).toMatch(/Últimos 7 dias\s*R\$\s*719,10\s*4 vendas, 9 peças/);
    expect(sales).toMatch(/Últimos 30 dias\s*R\$\s*2\.397,00\s*12 vendas, 30 peças/);
  });

  it('lists the best selling variants', async () => {
    await render();

    expect(section('best-selling')).toContain('Camiseta Básica Preto, M CAMBAS-PRE-M 7 peças');
  });

  it('says when nothing was sold in the last 30 days', async () => {
    await render({ ...overview(), bestSellingVariants: [] });

    expect(text()).toContain('Nenhuma venda nos últimos 30 dias.');
  });

  it('flags the variants below the low stock limit, marking the sold out ones', async () => {
    await render();

    expect(section('stock-summary')).toMatch(/Peças\s*118\s*Variantes ativas\s*40\s*Esgotadas\s*1/);
    expect(text()).toContain('Variantes ativas com menos de 2 peças.');
    const lowStock = section('low-stock');
    expect(lowStock).toMatch(/Cinto Couro Marrom, U CINCOU-MAR-U\s*Esgotada/);
    expect(lowStock).toMatch(/Camiseta Básica Branco, G CAMBAS-BRA-G\s*1 peça/);
  });

  it('links to the full low stock list when the summary shows only part of it', async () => {
    await render(overview({ lowStockCount: 14 }));

    const link = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll<HTMLAnchorElement>('a'),
    ).find((anchor) => anchor.textContent?.includes('Ver todas as 14'));
    expect(link?.getAttribute('href')).toBe('/estoque?situacao=estoque-baixo');
  });

  it('says when no variant is below the limit', async () => {
    await render(overview({ lowStockCount: 0, lowStockVariants: [] }));

    expect(text()).toContain('Nenhuma variante abaixo do limite.');
  });

  it('says when the alert is off, and offers the setting only to an administrator', async () => {
    await render(overview({ lowStockThreshold: 0, lowStockCount: 0, lowStockVariants: [] }));
    expect(text()).toContain('O aviso de estoque baixo está desligado.');
    expect(text()).not.toContain('Definir um limite');

    TestBed.resetTestingModule();
    await render(overview({ lowStockThreshold: 0, lowStockCount: 0, lowStockVariants: [] }), true);
    expect(text()).toContain('Definir um limite');
  });

  it('shows the error and loads again on request', async () => {
    await render(new HttpErrorResponse({ status: 500 }));

    expect(text()).toContain('Não foi possível carregar o resumo da loja.');

    overviewService.get.mockReturnValue(of(overview()));
    const retry = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll<HTMLButtonElement>('button'),
    ).find((button) => button.textContent?.includes('Tentar novamente'))!;
    retry.click();
    await fixture.whenStable();

    expect(overviewService.get).toHaveBeenCalledTimes(2);
    expect(section('sales-summary')).toContain('Hoje');
  });
});
