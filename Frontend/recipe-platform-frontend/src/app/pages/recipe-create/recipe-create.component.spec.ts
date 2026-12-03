import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { RecipeCreateComponent } from './recipe-create.component';
import { AuthService } from '../../services/auth.service';
import { RecipeService } from '../../services/recipe.service';
import { AdminRecipeService } from '../../services/admin-recipe.service';
import { AuthResponse } from '../../models/auth-response';

describe('RecipeCreateComponent', () => {
  let fixture: ComponentFixture<RecipeCreateComponent>;
  const user: AuthResponse = { userId: 2, name: 'Teste', role: 'User', token: 'ficticio', expiresAt: '2099-01-01T00:00:00Z' };
  const currentUser = signal<AuthResponse | null>(user);
  const api = { getCategories: vi.fn(), getValidatedIngredients: vi.fn(), submitRecipe: vi.fn(), submitRevision: vi.fn() };
  const admin = { update: vi.fn() };

  beforeEach(async () => {
    vi.resetAllMocks();
    currentUser.set(user);
    api.getCategories.mockReturnValue(of([{ id: 1, name: 'Sobremesas' }]));
    api.getValidatedIngredients.mockReturnValue(of([{ id: 1, title: 'Ovos', isValidated: true }]));
    api.submitRecipe.mockReturnValue(of({ id: 10 }));
    api.submitRevision.mockReturnValue(of({ revisionId: 20 }));
    admin.update.mockReturnValue(of({ message: 'Atualizada' }));
    await TestBed.configureTestingModule({
      imports: [RecipeCreateComponent],
      providers: [provideRouter([]), { provide: AuthService, useValue: { currentUser } },
        { provide: RecipeService, useValue: api }, { provide: AdminRecipeService, useValue: admin }],
    }).compileComponents();
    fixture = TestBed.createComponent(RecipeCreateComponent);
    fixture.detectChanges();
    await fixture.whenStable();
  });

  function fillForm(component: RecipeCreateComponent): void {
    component.title = '  Bolo  ';
    component.description = '  Preparação  ';
    component.categoryIds = [1];
    component.ingredients = [{ name: ' Ovos ', quantity: 2, unit: 4 }];
    component.steps = [{ title: ' Misturar ', description: ' Preparar ' }];
  }

  it('não submete sem categoria', () => {
    fixture.componentInstance.submitRecipe();
    expect(api.submitRecipe).not.toHaveBeenCalled();
    expect(fixture.componentInstance.error()).toContain('Seleciona pelo menos uma categoria');
  });

  it('mantém pelo menos um ingrediente e um passo', () => {
    const component = fixture.componentInstance;
    component.removeIngredient(0);
    component.removeStep(0);
    expect(component.ingredients).toHaveLength(1);
    expect(component.steps).toHaveLength(1);
  });

  it('submete os dados normalizados e numera os passos', () => {
    const component = fixture.componentInstance;
    fillForm(component);
    component.submitRecipe();
    expect(api.submitRecipe).toHaveBeenCalledWith(expect.objectContaining({ title: 'Bolo', categoryIds: [1], ingredients: [{ name: 'Ovos', quantity: 2, unit: 4 }], steps: [{ title: 'Misturar', description: 'Preparar', order: 1 }] }));
    expect(component.submittedId()).toBe(10);
  });

  it('utiliza uma revisão na edição de uma receita própria', () => {
    const component = fixture.componentInstance;
    fillForm(component);
    component.editId.set(10);
    component.editMode.set(true);
    component.editReady.set(true);
    component.submitRecipe();
    expect(api.submitRevision).toHaveBeenCalledWith(10, expect.objectContaining({ title: 'Bolo' }));
    expect(admin.update).not.toHaveBeenCalled();
    expect(component.submittedId()).toBe(20);
  });

  it('utiliza o endpoint administrativo no modo de edição Admin', () => {
    const component = fixture.componentInstance;
    currentUser.set({ ...user, role: 'Admin' });
    fillForm(component);
    component.adminEditMode.set(true);
    component.editMode.set(true);
    component.editReady.set(true);
    component.editId.set(10);
    component.submitRecipe();
    expect(admin.update).toHaveBeenCalledWith(10, expect.objectContaining({ title: 'Bolo' }));
    expect(api.submitRevision).not.toHaveBeenCalled();
  });

  it('envia o endereço HTTPS da fotografia', () => {
    const component = fixture.componentInstance;
    fillForm(component);
    component.imageUrl = '  https://example.com/bolo.jpg  ';
    component.submitRecipe();
    expect(api.submitRecipe).toHaveBeenCalledWith(expect.objectContaining({ imageUrl: 'https://example.com/bolo.jpg' }));
  });

  it('impede o envio de uma fotografia com endereço inválido', () => {
    const component = fixture.componentInstance;
    fillForm(component);
    component.imageUrl = 'http://example.com/bolo.jpg';
    component.submitRecipe();
    expect(api.submitRecipe).not.toHaveBeenCalled();
    expect(component.error()).toContain('HTTPS');
  });

  it('envia null quando a fotografia é removida numa revisão', () => {
    const component = fixture.componentInstance;
    fillForm(component);
    component.editId.set(10);
    component.editMode.set(true);
    component.editReady.set(true);
    component.imageUrl = '';
    component.submitRecipe();
    expect(api.submitRevision).toHaveBeenCalledWith(10, expect.objectContaining({ imageUrl: null }));
  });
});
