import { Routes } from '@angular/router';

import { adminGuard } from './core/auth/admin.guard';
import { authGuard } from './core/auth/auth.guard';

export const routes: Routes = [
  {
    path: 'login',
    title: 'Entrar | Valenccia',
    loadComponent: () => import('./features/login/login').then((m) => m.Login),
  },
  {
    path: 'esqueci-minha-senha',
    title: 'Esqueci minha senha | Valenccia',
    loadComponent: () =>
      import('./features/forgot-password/forgot-password').then((m) => m.ForgotPassword),
  },
  {
    // The path is part of the link in the password reset email built by the API.
    path: 'redefinir-senha',
    title: 'Redefinir senha | Valenccia',
    loadComponent: () =>
      import('./features/reset-password/reset-password').then((m) => m.ResetPassword),
  },
  {
    path: '',
    canActivate: [authGuard],
    loadComponent: () => import('./core/layout/shell').then((m) => m.Shell),
    children: [
      {
        path: '',
        pathMatch: 'full',
        title: 'Visão geral | Valenccia',
        loadComponent: () => import('./features/home/home').then((m) => m.Home),
      },
      {
        path: 'vendas',
        title: 'Vendas | Valenccia',
        loadComponent: () => import('./features/sales/sales').then((m) => m.Sales),
      },
      {
        path: 'vendas/nova',
        title: 'Nova venda | Valenccia',
        loadComponent: () => import('./features/sales/new-sale').then((m) => m.NewSale),
      },
      {
        path: 'vendas/:id',
        title: 'Venda | Valenccia',
        loadComponent: () => import('./features/sales/sale-detail').then((m) => m.SaleDetail),
      },
      {
        path: 'produtos',
        title: 'Produtos | Valenccia',
        loadComponent: () => import('./features/products/products').then((m) => m.Products),
      },
      {
        path: 'produtos/novo',
        title: 'Novo produto | Valenccia',
        canActivate: [adminGuard],
        loadComponent: () => import('./features/products/product-form').then((m) => m.ProductForm),
      },
      {
        path: 'produtos/importar',
        title: 'Importar planilha | Valenccia',
        canActivate: [adminGuard],
        loadComponent: () =>
          import('./features/imports/product-import').then((m) => m.ProductImport),
      },
      {
        path: 'produtos/:id',
        title: 'Produto | Valenccia',
        loadComponent: () => import('./features/products/product-form').then((m) => m.ProductForm),
      },
      {
        path: 'estoque',
        title: 'Estoque | Valenccia',
        loadComponent: () => import('./features/stock/stock').then((m) => m.Stock),
      },
      {
        path: 'estoque/movimentacoes',
        title: 'Movimentações de estoque | Valenccia',
        loadComponent: () =>
          import('./features/stock/stock-movements').then((m) => m.StockMovements),
      },
      {
        path: 'clientes',
        title: 'Clientes | Valenccia',
        loadComponent: () => import('./features/customers/customers').then((m) => m.Customers),
      },
      {
        path: 'clientes/novo',
        title: 'Novo cliente | Valenccia',
        loadComponent: () =>
          import('./features/customers/customer-form').then((m) => m.CustomerForm),
      },
      {
        path: 'clientes/inativos',
        title: 'Clientes sem compras | Valenccia',
        loadComponent: () =>
          import('./features/customers/inactive-customers').then((m) => m.InactiveCustomers),
      },
      {
        path: 'clientes/:id',
        title: 'Cliente | Valenccia',
        loadComponent: () =>
          import('./features/customers/customer-form').then((m) => m.CustomerForm),
      },
      {
        path: 'categorias',
        title: 'Categorias | Valenccia',
        loadComponent: () => import('./features/categories/categories').then((m) => m.Categories),
      },
      {
        path: 'alterar-senha',
        title: 'Alterar senha | Valenccia',
        loadComponent: () =>
          import('./features/change-password/change-password').then((m) => m.ChangePassword),
      },
      {
        path: 'usuarios',
        title: 'Usuários | Valenccia',
        canActivate: [adminGuard],
        loadComponent: () => import('./features/users/users').then((m) => m.Users),
      },
      {
        path: 'loja',
        title: 'Loja | Valenccia',
        canActivate: [adminGuard],
        loadComponent: () =>
          import('./features/store-settings/store-settings').then((m) => m.StoreSettings),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
