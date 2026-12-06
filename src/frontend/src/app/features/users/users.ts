import { Component, computed, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ConfirmationService, MessageService } from 'primeng/api';
import { ButtonDirective } from 'primeng/button';
import { Dialog } from 'primeng/dialog';
import { InputText } from 'primeng/inputtext';
import { Message } from 'primeng/message';
import { Select } from 'primeng/select';
import { TableModule } from 'primeng/table';
import { Tag } from 'primeng/tag';

import { AuthService } from '../../core/auth/auth.service';
import { extractErrorMessage } from '../../core/auth/error-utils';
import { ROLE_LABELS, UserRole } from '../../core/auth/models';
import { passwordsMatchValidator, strongPasswordValidator } from '../../core/auth/validators';
import { StoreUser, UsersService } from './users.service';

@Component({
  selector: 'app-users',
  imports: [
    ReactiveFormsModule,
    ButtonDirective,
    Dialog,
    InputText,
    Message,
    Select,
    TableModule,
    Tag,
  ],
  templateUrl: './users.html',
})
export class Users {
  private readonly fb = inject(FormBuilder);
  private readonly usersService = inject(UsersService);
  private readonly authService = inject(AuthService);
  private readonly messageService = inject(MessageService);
  private readonly confirmationService = inject(ConfirmationService);

  protected readonly roleOptions: { label: string; value: UserRole }[] = [
    { label: ROLE_LABELS.Attendant, value: 'Attendant' },
    { label: ROLE_LABELS.Administrator, value: 'Administrator' },
  ];

  protected readonly users = signal<StoreUser[]>([]);
  protected readonly loading = signal(true);
  protected readonly loadError = signal<string | null>(null);
  protected readonly currentUserId = computed(() => this.authService.currentUser()?.id);

  protected readonly dialogVisible = signal(false);
  protected readonly submitting = signal(false);
  protected readonly formError = signal<string | null>(null);

  protected readonly form = this.fb.nonNullable.group(
    {
      name: ['', [Validators.required, Validators.maxLength(100)]],
      email: ['', [Validators.required, Validators.email]],
      role: ['Attendant' as UserRole, [Validators.required]],
      password: ['', [Validators.required, strongPasswordValidator]],
      confirmPassword: ['', [Validators.required]],
    },
    { validators: [passwordsMatchValidator('password', 'confirmPassword')] },
  );

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.loadError.set(null);

    this.usersService.list().subscribe({
      next: (users) => {
        this.users.set(users);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.loadError.set(extractErrorMessage(error, 'Não foi possível carregar os usuários.'));
        this.loading.set(false);
      },
    });
  }

  protected roleLabel(role: UserRole): string {
    return ROLE_LABELS[role];
  }

  protected isInvalid(control: AbstractControl): boolean {
    return control.invalid && control.touched;
  }

  protected passwordsMismatch(): boolean {
    return this.form.hasError('passwordsMismatch') && this.form.controls.confirmPassword.touched;
  }

  protected openCreateDialog(): void {
    this.form.reset();
    this.formError.set(null);
    this.dialogVisible.set(true);
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.formError.set(null);

    const { name, email, role, password } = this.form.getRawValue();

    this.usersService.create({ name, email, role, password }).subscribe({
      next: (user) => {
        this.submitting.set(false);
        this.dialogVisible.set(false);
        this.messageService.add({ severity: 'success', summary: `Usuário ${user.name} criado.` });
        this.load();
      },
      error: (error: unknown) => {
        this.submitting.set(false);
        this.formError.set(extractErrorMessage(error));
      },
    });
  }

  protected confirmStatusChange(user: StoreUser): void {
    const deactivating = user.isActive;

    this.confirmationService.confirm({
      header: deactivating ? 'Desativar usuário' : 'Ativar usuário',
      message: deactivating
        ? `${user.name} não poderá mais entrar no sistema. Uma sessão já aberta é encerrada em até 15 minutos.`
        : `${user.name} poderá entrar novamente no sistema.`,
      acceptLabel: deactivating ? 'Desativar' : 'Ativar',
      rejectLabel: 'Cancelar',
      acceptButtonProps: { severity: deactivating ? 'danger' : 'primary' },
      rejectButtonProps: { severity: 'secondary', outlined: true },
      accept: () => this.changeStatus(user, !deactivating),
    });
  }

  private changeStatus(user: StoreUser, isActive: boolean): void {
    this.usersService.setActive(user.id, isActive).subscribe({
      next: () => {
        this.messageService.add({
          severity: 'success',
          summary: `Usuário ${user.name} ${isActive ? 'ativado' : 'desativado'}.`,
        });
        this.load();
      },
      error: (error: unknown) => {
        this.messageService.add({ severity: 'error', summary: extractErrorMessage(error) });
      },
    });
  }
}
