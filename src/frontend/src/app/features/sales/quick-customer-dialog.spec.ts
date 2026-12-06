import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';

import { Customer, CustomersService } from '../customers/customers.service';
import { QuickCustomerDialog } from './quick-customer-dialog';

describe('QuickCustomerDialog', () => {
  let fixture: ComponentFixture<QuickCustomerDialog>;
  let component: QuickCustomerDialog;
  let customersService: { create: ReturnType<typeof vi.fn> };
  let created: Customer[];

  beforeEach(() => {
    customersService = {
      create: vi.fn((fields) => of({ ...fields, id: 'c9' })),
    };

    TestBed.configureTestingModule({
      imports: [QuickCustomerDialog],
      providers: [{ provide: CustomersService, useValue: customersService }],
    });

    fixture = TestBed.createComponent(QuickCustomerDialog);
    component = fixture.componentInstance;
    component.visible.set(true);
    created = [];
    component.created.subscribe((customer) => created.push(customer));
  });

  it('registers the customer, hands it to the sale and closes', () => {
    component['form'].setValue({
      name: 'Bruna Lima',
      phone: '(51) 3333-4444',
      email: '',
      acceptsCommercialContact: true,
    });

    component['submit']();

    expect(customersService.create).toHaveBeenCalledWith({
      name: 'Bruna Lima',
      phone: '(51) 3333-4444',
      email: null,
      preferredChannel: null,
      acceptsCommercialContact: true,
    });
    expect(created.map((customer) => customer.id)).toEqual(['c9']);
    expect(component.visible()).toBe(false);
  });

  it('does not register a customer with a phone missing the area code', () => {
    component['form'].patchValue({ name: 'Bruna Lima', phone: '3333-4444' });

    component['submit']();

    expect(customersService.create).not.toHaveBeenCalled();
    expect(component.visible()).toBe(true);
  });
});
