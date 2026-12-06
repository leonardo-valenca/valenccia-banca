import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Confirmation, ConfirmationService, MessageService } from 'primeng/api';
import { of, throwError } from 'rxjs';

import { AuthService } from '../../core/auth/auth.service';
import { Users } from './users';
import { StoreUser, UsersService } from './users.service';

describe('Users', () => {
  const administrator: StoreUser = {
    id: 'administrator-id',
    name: 'Maria Silva',
    email: 'maria@example.com',
    role: 'Administrator',
    isActive: true,
    createdAtUtc: '2026-11-01T12:00:00Z',
  };
  const attendant: StoreUser = {
    id: 'attendant-id',
    name: 'João Souza',
    email: 'joao@example.com',
    role: 'Attendant',
    isActive: true,
    createdAtUtc: '2026-11-02T12:00:00Z',
  };

  let fixture: ComponentFixture<Users>;
  let component: Users;
  let usersService: {
    list: ReturnType<typeof vi.fn>;
    create: ReturnType<typeof vi.fn>;
    setActive: ReturnType<typeof vi.fn>;
  };
  let confirmationService: ConfirmationService;
  let messageService: MessageService;

  async function render() {
    TestBed.configureTestingModule({
      imports: [Users],
      providers: [
        MessageService,
        ConfirmationService,
        { provide: UsersService, useValue: usersService },
        {
          provide: AuthService,
          useValue: { currentUser: signal({ id: administrator.id }) },
        },
      ],
    });

    confirmationService = TestBed.inject(ConfirmationService);
    messageService = TestBed.inject(MessageService);
    fixture = TestBed.createComponent(Users);
    component = fixture.componentInstance;
    await fixture.whenStable();
  }

  function statusButtonLabels(): (string | null)[] {
    return Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('button[aria-label]'),
      (button) => button.getAttribute('aria-label'),
    );
  }

  function fillNewUser(overrides: Partial<{ password: string; confirmPassword: string }> = {}) {
    component['form'].setValue({
      name: 'Ana Lima',
      email: 'ana@example.com',
      role: 'Attendant',
      password: 'StrongPass1!',
      confirmPassword: 'StrongPass1!',
      ...overrides,
    });
  }

  beforeEach(() => {
    usersService = {
      list: vi.fn(() => of([administrator, attendant])),
      create: vi.fn(),
      setActive: vi.fn(() => of(void 0)),
    };
  });

  it('lists the users of the store with their role in Portuguese', async () => {
    await render();

    const text = (fixture.nativeElement as HTMLElement).textContent;
    expect(text).toContain('Maria Silva');
    expect(text).toContain('João Souza');
    expect(text).toContain('Administrador');
    expect(text).toContain('Atendente');
  });

  it('does not offer to deactivate the user who is logged in', async () => {
    await render();

    expect(statusButtonLabels()).toEqual(['Desativar João Souza']);
  });

  it('shows the error and a retry when the list cannot be loaded', async () => {
    usersService.list.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 0 })));

    await render();

    expect(component['loadError']()).toBe('Não foi possível carregar os usuários.');
  });

  it('does not submit a new user whose passwords do not match', async () => {
    await render();
    fillNewUser({ confirmPassword: 'Different1!' });

    component['submit']();

    expect(usersService.create).not.toHaveBeenCalled();
  });

  it('creates the user, closes the dialog, confirms and reloads the list', async () => {
    usersService.create.mockReturnValue(of({ ...attendant, id: 'new-id', name: 'Ana Lima' }));
    await render();
    const add = vi.spyOn(messageService, 'add');
    component['openCreateDialog']();
    fillNewUser();

    component['submit']();

    expect(usersService.create).toHaveBeenCalledWith({
      name: 'Ana Lima',
      email: 'ana@example.com',
      role: 'Attendant',
      password: 'StrongPass1!',
    });
    expect(component['dialogVisible']()).toBe(false);
    expect(add).toHaveBeenCalledWith(expect.objectContaining({ severity: 'success' }));
    expect(usersService.list).toHaveBeenCalledTimes(2);
  });

  it('keeps the dialog open with the server message when creation fails', async () => {
    usersService.create.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: { errors: { 'User.EmailAlreadyInUse': ['Este e-mail já está cadastrado.'] } },
          }),
      ),
    );
    await render();
    component['openCreateDialog']();
    fillNewUser();

    component['submit']();

    expect(component['dialogVisible']()).toBe(true);
    expect(component['formError']()).toBe('Este e-mail já está cadastrado.');
  });

  it('deactivates a user only after the confirmation is accepted', async () => {
    await render();
    let confirmation: Confirmation | undefined;
    vi.spyOn(confirmationService, 'confirm').mockImplementation((options) => {
      confirmation = options;
      return confirmationService;
    });

    component['confirmStatusChange'](attendant);
    expect(usersService.setActive).not.toHaveBeenCalled();

    confirmation?.accept?.();

    expect(usersService.setActive).toHaveBeenCalledWith('attendant-id', false);
    expect(usersService.list).toHaveBeenCalledTimes(2);
  });
});
