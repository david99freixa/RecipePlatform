import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { MyRecipesComponent } from './my-recipes.component';
import { AuthService } from '../../services/auth.service';
import { RecipeService } from '../../services/recipe.service';
import { RecipeNotificationService } from '../../services/recipe-notification.service';
import { MyRecipe } from '../../models/my-recipe';
import { AuthResponse } from '../../models/auth-response';

describe('MyRecipesComponent', () => {
  let fixture: ComponentFixture<MyRecipesComponent>;
  const user: AuthResponse = { userId: 902, name: 'Teste', role: 'User', token: 'ficticio', expiresAt: '2099-01-01T00:00:00Z' };
  const currentUser = signal<AuthResponse | null>(user);
  const api = { getMyRecipes: vi.fn(), deleteMyRecipe: vi.fn() };
  const notifications = { markAsRead: vi.fn() };
  const recipe: MyRecipe = {
    id: 901, title: 'Receita de teste', description: 'Preparação', durationInMinutes: 15, difficulty: 'Easy', status: 'Approved',
    rejectionReason: null, reviewedAt: '2026-01-01T00:00:00Z', latestRevisionStatus: 'Rejected',
    latestRevisionRejectionReason: 'Corrigir o título', latestRevisionReviewedAt: '2026-01-02T00:00:00Z',
  };
  const storageKey = `recipePlatform-dismissed-${user.userId}-${recipe.id}-${recipe.latestRevisionReviewedAt}`;

  beforeEach(async () => {
    vi.resetAllMocks();
    currentUser.set(user);
    localStorage.removeItem(storageKey);
    api.getMyRecipes.mockReturnValue(of([recipe]));
    api.deleteMyRecipe.mockReturnValue(of({ message: 'Receita eliminada com sucesso.' }));
    await TestBed.configureTestingModule({
      imports: [MyRecipesComponent],
      providers: [provideRouter([]), { provide: AuthService, useValue: { currentUser } },
        { provide: RecipeService, useValue: api }, { provide: RecipeNotificationService, useValue: notifications }],
    }).compileComponents();
    fixture = TestBed.createComponent(MyRecipesComponent);
    fixture.detectChanges();
    await fixture.whenStable();
  });

  afterEach(() => {
    localStorage.removeItem(storageKey);
    vi.restoreAllMocks();
  });

  it('apresenta o motivo de rejeição mantendo a receita aprovada', () => {
    const text = fixture.nativeElement.textContent;
    expect(text).toContain('Aprovada');
    expect(text).toContain('Corrigir o título');
    expect(notifications.markAsRead).toHaveBeenCalledWith([recipe], user.userId);
  });

  it('dispensa o aviso e guarda a preferência no browser', () => {
    const close = fixture.nativeElement.querySelector('button[aria-label="Fechar aviso de rejeição"]') as HTMLButtonElement;
    close.click();
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).not.toContain('Corrigir o título');
    expect(localStorage.getItem(storageKey)).toBe('true');
    expect(fixture.componentInstance.recipes()).toHaveLength(1);
  });

  it('desativa a edição durante uma revisão pendente', () => {
    fixture.componentInstance.recipes.set([{ ...recipe, latestRevisionStatus: 'Pending' }]);
    fixture.detectChanges();
    const buttons = Array.from(fixture.nativeElement.querySelectorAll('button')) as HTMLButtonElement[];
    const pending = buttons.find(button => button.textContent?.includes('Edição pendente'));
    expect(pending?.disabled).toBe(true);
  });

  it('não elimina quando o autor cancela a confirmação', () => {
    vi.spyOn(window, 'confirm').mockReturnValue(false);
    fixture.componentInstance.deleteRecipe(recipe);
    expect(api.deleteMyRecipe).not.toHaveBeenCalled();
  });

  it('elimina uma receita aprovada quando o autor confirma', () => {
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    api.getMyRecipes.mockReturnValue(of([]));
    fixture.componentInstance.deleteRecipe(recipe);
    expect(api.deleteMyRecipe).toHaveBeenCalledWith(recipe.id);
    expect(fixture.componentInstance.recipes()).toHaveLength(0);
    expect(fixture.componentInstance.success()).toContain('eliminada');
  });
});
