import { CurrencyPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ButtonDirective } from 'primeng/button';
import { Message } from 'primeng/message';
import { Tag } from 'primeng/tag';

import { AuthService } from '../../core/auth/auth.service';
import { extractErrorMessage } from '../../core/auth/error-utils';
import { LOW_STOCK_STATUS_PARAM } from '../stock/stock.service';
import { Overview, OverviewService, SalesPeriod } from './overview.service';

function startOfToday(): Date {
  const now = new Date();
  return new Date(now.getFullYear(), now.getMonth(), now.getDate());
}

@Component({
  selector: 'app-home',
  imports: [CurrencyPipe, RouterLink, ButtonDirective, Message, Tag],
  templateUrl: './home.html',
})
export class Home {
  private readonly authService = inject(AuthService);
  private readonly overviewService = inject(OverviewService);

  protected readonly user = this.authService.currentUser;
  protected readonly isAdministrator = this.authService.isAdministrator;
  protected readonly lowStockQueryParams = { situacao: LOW_STOCK_STATUS_PARAM };

  protected readonly overview = signal<Overview | null>(null);
  protected readonly loading = signal(true);
  protected readonly loadError = signal<string | null>(null);

  protected readonly salesPeriods = computed<{ label: string; period: SalesPeriod }[]>(() => {
    const overview = this.overview();
    if (!overview) {
      return [];
    }
    return [
      { label: 'Hoje', period: overview.today },
      { label: 'Últimos 7 dias', period: overview.last7Days },
      { label: 'Últimos 30 dias', period: overview.last30Days },
    ];
  });

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.loadError.set(null);

    this.overviewService.get(startOfToday()).subscribe({
      next: (overview) => {
        this.overview.set(overview);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.loadError.set(
          extractErrorMessage(error, 'Não foi possível carregar o resumo da loja.'),
        );
        this.loading.set(false);
      },
    });
  }

  protected pieces(count: number): string {
    return count === 1 ? '1 peça' : `${count} peças`;
  }

  protected sales(count: number): string {
    return count === 1 ? '1 venda' : `${count} vendas`;
  }
}
