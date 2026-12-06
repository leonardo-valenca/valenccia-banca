import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ConfirmationService, MessageService } from 'primeng/api';
import { ButtonDirective } from 'primeng/button';
import { Dialog } from 'primeng/dialog';
import { InputText } from 'primeng/inputtext';
import { Message } from 'primeng/message';
import { TableModule } from 'primeng/table';
import { Tag } from 'primeng/tag';
import { Observable } from 'rxjs';

import { AuthService } from '../../core/auth/auth.service';
import { extractErrorMessage } from '../../core/auth/error-utils';
import { CategoriesService, Category } from './categories.service';

@Component({
  selector: 'app-categories',
  imports: [ReactiveFormsModule, ButtonDirective, Dialog, InputText, Message, TableModule, Tag],
  templateUrl: './categories.html',
})
export class Categories {
  private readonly fb = inject(FormBuilder);
  private readonly categoriesService = inject(CategoriesService);
  private readonly messageService = inject(MessageService);
  private readonly confirmationService = inject(ConfirmationService);

  /** Attendants see the categories; only administrators change them. */
  protected readonly canEdit = inject(AuthService).isAdministrator;

  protected readonly categories = signal<Category[]>([]);
  protected readonly loading = signal(true);
  protected readonly loadError = signal<string | null>(null);

  protected readonly dialogVisible = signal(false);
  /** The category being renamed, or null when creating one. */
  protected readonly editing = signal<Category | null>(null);
  protected readonly submitting = signal(false);
  protected readonly formError = signal<string | null>(null);

  protected readonly form = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(60)]],
  });

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.loadError.set(null);

    this.categoriesService.list().subscribe({
      next: (categories) => {
        this.categories.set(categories);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.loadError.set(extractErrorMessage(error, 'Não foi possível carregar as categorias.'));
        this.loading.set(false);
      },
    });
  }

  protected get nameInvalid(): boolean {
    const control = this.form.controls.name;
    return control.invalid && control.touched;
  }

  protected openCreateDialog(): void {
    this.openDialog(null);
  }

  protected openRenameDialog(category: Category): void {
    this.openDialog(category);
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.formError.set(null);

    const name = this.form.getRawValue().name;
    const editing = this.editing();
    const request: Observable<unknown> = editing
      ? this.categoriesService.rename(editing.id, name)
      : this.categoriesService.create(name);

    request.subscribe({
      next: () => {
        this.submitting.set(false);
        this.dialogVisible.set(false);
        this.messageService.add({
          severity: 'success',
          summary: editing ? 'Categoria renomeada.' : 'Categoria criada.',
        });
        this.load();
      },
      error: (error: unknown) => {
        this.submitting.set(false);
        this.formError.set(extractErrorMessage(error));
      },
    });
  }

  protected confirmStatusChange(category: Category): void {
    if (!category.isActive) {
      this.changeStatus(category, true);
      return;
    }

    this.confirmationService.confirm({
      header: 'Inativar categoria',
      message: `${category.name} deixa de aparecer ao escolher a categoria de um produto. Os produtos que já estão nela continuam como estão.`,
      acceptLabel: 'Inativar',
      rejectLabel: 'Cancelar',
      acceptButtonProps: { severity: 'danger' },
      rejectButtonProps: { severity: 'secondary', outlined: true },
      accept: () => this.changeStatus(category, false),
    });
  }

  private openDialog(category: Category | null): void {
    this.editing.set(category);
    this.form.reset({ name: category?.name ?? '' });
    this.formError.set(null);
    this.dialogVisible.set(true);
  }

  private changeStatus(category: Category, isActive: boolean): void {
    this.categoriesService.setActive(category.id, isActive).subscribe({
      next: () => {
        this.messageService.add({
          severity: 'success',
          summary: `Categoria ${category.name} ${isActive ? 'ativada' : 'inativada'}.`,
        });
        this.load();
      },
      error: (error: unknown) => {
        this.messageService.add({ severity: 'error', summary: extractErrorMessage(error) });
      },
    });
  }
}
