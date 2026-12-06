import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { ConfirmDialog } from 'primeng/confirmdialog';
import { Drawer } from 'primeng/drawer';
import { Toast } from 'primeng/toast';

import { AuthService } from '../auth/auth.service';
import { ROLE_LABELS } from '../auth/models';

interface NavigationItem {
  label: string;
  path: string;
  exact: boolean;
  administratorOnly: boolean;
}

const NAVIGATION: NavigationItem[] = [
  { label: 'Visão geral', path: '/', exact: true, administratorOnly: false },
  { label: 'Vendas', path: '/vendas', exact: false, administratorOnly: false },
  { label: 'Produtos', path: '/produtos', exact: false, administratorOnly: false },
  { label: 'Categorias', path: '/categorias', exact: false, administratorOnly: false },
  { label: 'Estoque', path: '/estoque', exact: false, administratorOnly: false },
  { label: 'Clientes', path: '/clientes', exact: false, administratorOnly: false },
  { label: 'Usuários', path: '/usuarios', exact: false, administratorOnly: true },
  { label: 'Loja', path: '/loja', exact: false, administratorOnly: true },
];

@Component({
  selector: 'app-shell',
  imports: [
    NgTemplateOutlet,
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    ConfirmDialog,
    Drawer,
    Toast,
  ],
  templateUrl: './shell.html',
})
export class Shell {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly user = this.authService.currentUser;

  protected readonly roleLabel = computed(() => {
    const user = this.user();
    return user ? ROLE_LABELS[user.role] : '';
  });

  protected readonly navigation = computed(() =>
    NAVIGATION.filter((item) => !item.administratorOnly || this.authService.isAdministrator()),
  );

  protected readonly menuOpen = signal(false);

  protected logout(): void {
    this.authService.logout().subscribe(() => this.router.navigateByUrl('/login'));
  }
}
