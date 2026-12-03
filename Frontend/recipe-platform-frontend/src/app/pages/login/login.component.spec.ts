import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of, throwError } from 'rxjs';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { LoginComponent } from './login.component';
import { AuthService } from '../../services/auth.service';

describe('LoginComponent', () => {
  let fixture: ComponentFixture<LoginComponent>;
  const api = { login: vi.fn(), saveSession: vi.fn() };
  const response = { userId: 2, name: 'Teste', role: 'User', token: 'ficticio', expiresAt: '2099-01-01T00:00:00Z' };

  beforeEach(async () => {
    vi.resetAllMocks();
    api.login.mockReturnValue(of(response));
    await TestBed.configureTestingModule({
      imports: [LoginComponent],
      providers: [provideRouter([]), { provide: AuthService, useValue: api }],
    }).compileComponents();
    fixture = TestBed.createComponent(LoginComponent);
    fixture.detectChanges();
    await fixture.whenStable();
  });

  afterEach(() => vi.restoreAllMocks());

  it('guarda a sessão e limpa a password após login válido', () => {
    vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    const component = fixture.componentInstance;
    component.email = ' user@example.test ';
    component.password = 'PasswordFicticia';
    component.onSubmit();
    expect(api.login).toHaveBeenCalledWith({ email: 'user@example.test', password: 'PasswordFicticia' });
    expect(api.saveSession).toHaveBeenCalledWith(response);
    expect(component.password).toBe('');
    expect(component.loading()).toBe(false);
  });

  it('apresenta o erro de credenciais inválidas e não guarda sessão', () => {
    api.login.mockReturnValue(throwError(() => ({ status: 401 })));
    fixture.componentInstance.onSubmit();
    fixture.detectChanges();
    expect(api.saveSession).not.toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('Email ou palavra-passe incorretos.');
    expect(fixture.componentInstance.loading()).toBe(false);
  });
});
