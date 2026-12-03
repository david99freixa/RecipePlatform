import { RecipeImageComponent } from '../../shared/recipe-image/recipe-image.component';
import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../services/auth.service';
import { CommentService } from '../../services/comment.service';
import { RecipeComment } from '../../models/recipe-detail';
import { RecipeService } from '../../services/recipe.service';
import { RecipeDetail, RecipeIngredient } from '../../models/recipe-detail';
import { RatingService } from '../../services/rating.service';
import { FavoriteService } from '../../services/favorite.service';

@Component({
  selector: 'app-recipe-detail',
  standalone: true,
  imports: [RecipeImageComponent, RouterLink, DatePipe, DecimalPipe, FormsModule],
  templateUrl: './recipe-detail.component.html',
  styleUrl: './recipe-detail.component.css',
})
export class RecipeDetailComponent implements OnInit {
  // Injetar o Service e a rota atual
  private readonly recipeService = inject(RecipeService);
  private readonly route = inject(ActivatedRoute);

  // Guardar os detalhes e o estado da página
  readonly recipe = signal<RecipeDetail | null>(null);
  readonly loading = signal(true);
  readonly error = signal('');

  // Services de autenticação e comentários
  readonly auth = inject(AuthService);
  private readonly commentService = inject(CommentService);

  // Texto do novo comentário
  newCommentText = '';

  // Controlo da edição de comentários
  readonly editingCommentId = signal<number | null>(null);
  editCommentText = '';

  // Estados e mensagens
  readonly savingComment = signal(false);
  readonly deletingCommentId = signal<number | null>(null);
  readonly commentError = signal('');
  readonly commentSuccess = signal('');

  // Service responsável pelas avaliações
  private readonly ratingService = inject(RatingService);

  // Estrelas disponíveis
  readonly stars = [1, 2, 3, 4, 5];

  // Avaliação selecionada
  readonly ratingValue = signal(0);

  // Estado e mensagens da avaliação
  readonly ratingSaving = signal(false);
  readonly ratingError = signal('');
  readonly ratingSuccess = signal('');

  // Guardar o utilizador que avaliou nesta página
  readonly ratedUserId = signal<number | null>(null);

  // Service de favoritos
  private readonly favoriteService = inject(FavoriteService);

  // Estado do favorito desta receita
  readonly isFavorite = signal(false);
  readonly favoriteLoading = signal(false);
  readonly favoriteReady = signal(false);
  readonly favoriteSaving = signal(false);

  // Mensagens de resultado
  readonly favoriteError = signal('');
  readonly favoriteSuccess = signal('');

  ngOnInit(): void {
    // Obter o ID da receita a partir do URL
    const id = Number(this.route.snapshot.paramMap.get('id'));

    // Validar o ID recebido
    if (!Number.isInteger(id) || id <= 0) {
      this.error.set('ID de receita inválido.');
      this.loading.set(false);
      return;
    }

    // Pedir os detalhes à nossa WebAPI
    this.recipeService.getById(id).subscribe({
      next: (data) => {
        this.recipe.set(data);
        this.loading.set(false);
      },

      error: (err) => {
        console.error(err);
        this.error.set('Não foi possível encontrar a receita.');
        this.loading.set(false);
      },
    });

    // Consultar o estado de favorito desta receita
    this.loadFavoriteStatus(id);
  }

  // Formatar o ingrediente para apresentação em português
  formatIngredient(item: RecipeIngredient): string {
    // Traduzir as unidades para abreviaturas
    const units: Record<string, string> = {
      Grams: 'g',
      Kilograms: 'kg',
      Liters: 'L',
      Milliliters: 'ml',
    };

    const name = item.name.toLowerCase();

    // Para unidades inteiras, mostrar apenas a quantidade
    if (item.unit === 'Units') {
      return `${item.quantity} ${name}`;
    }

    return `${item.quantity} ${units[item.unit] ?? item.unit} de ${name}`;
  }

  // Traduzir a dificuldade para português
  formatDifficulty(difficulty: string): string {
    const difficulties: Record<string, string> = {
      Easy: 'Fácil',
      Medium: 'Média',
      Hard: 'Difícil',
    };

    return difficulties[difficulty] ?? difficulty;
  }

  // Atualizar os detalhes da receita após uma alteração
  refreshRecipe(): void {
    const id = this.recipe()?.id;

    if (!id) {
      return;
    }

    this.recipeService.getById(id).subscribe({
      next: (data) => this.recipe.set(data),
      error: (err) => {
        console.error(err);
        this.commentError.set('Não foi possível atualizar os comentários.');
      },
    });
  }

  // Criar um comentário
  addComment(): void {
    const recipeId = this.recipe()?.id;
    const text = this.newCommentText.trim();

    if (
      !recipeId ||
      !this.auth.currentUser() ||
      !text ||
      text.length > 1000 ||
      this.savingComment()
    ) {
      return;
    }

    this.savingComment.set(true);
    this.commentError.set('');
    this.commentSuccess.set('');

    this.commentService.create(recipeId, text).subscribe({
      next: () => {
        this.newCommentText = '';
        this.savingComment.set(false);
        this.commentSuccess.set('Comentário publicado com sucesso!');
        this.refreshRecipe();
      },
      error: (err) => {
        console.error(err);
        this.savingComment.set(false);
        this.commentError.set(
          err.status === 401
            ? 'Sessão expirada. Faz Login novamente.'
            : 'Não foi possível publicar o comentário.',
        );
      },
    });
  }

  // Abrir o formulário de edição
  startEditComment(comment: RecipeComment): void {
    if (this.auth.currentUser()?.userId !== comment.userId) {
      return;
    }

    this.editingCommentId.set(comment.id);
    this.editCommentText = comment.text;
    this.commentError.set('');
  }

  // Cancelar a edição
  cancelEditComment(): void {
    this.editingCommentId.set(null);
    this.editCommentText = '';
  }

  // Guardar o comentário editado
  saveEditComment(): void {
    const recipeId = this.recipe()?.id;
    const commentId = this.editingCommentId();
    const text = this.editCommentText.trim();

    if (!recipeId || commentId === null || !text || text.length > 1000 || this.savingComment()) {
      return;
    }

    this.savingComment.set(true);
    this.commentError.set('');
    this.commentSuccess.set('');

    this.commentService.update(recipeId, commentId, text).subscribe({
      next: () => {
        this.savingComment.set(false);
        this.cancelEditComment();
        this.commentSuccess.set('Comentário atualizado com sucesso!');
        this.refreshRecipe();
      },
      error: (err) => {
        console.error(err);
        this.savingComment.set(false);
        this.commentError.set(
          err.status === 403
            ? 'Só podes editar os teus comentários.'
            : 'Não foi possível editar o comentário.',
        );
      },
    });
  }

  // Eliminar um comentário do próprio utilizador
  deleteComment(comment: RecipeComment): void {
    const recipeId = this.recipe()?.id;

    if (
      !recipeId ||
      this.auth.currentUser()?.userId !== comment.userId ||
      this.deletingCommentId() !== null
    ) {
      return;
    }

    // Pedir confirmação antes de eliminar
    if (!window.confirm('Queres mesmo eliminar este comentário?')) {
      return;
    }

    this.deletingCommentId.set(comment.id);
    this.commentError.set('');
    this.commentSuccess.set('');

    this.commentService.delete(recipeId, comment.id).subscribe({
      next: () => {
        this.deletingCommentId.set(null);
        this.cancelEditComment();
        this.commentSuccess.set('Comentário eliminado com sucesso!');
        this.refreshRecipe();
      },
      error: (err) => {
        console.error(err);
        this.deletingCommentId.set(null);
        this.commentError.set('Não foi possível eliminar o comentário.');
      },
    });
  }

  // Enviar uma avaliação para a WebAPI
  rateRecipe(): void {
    const recipeId = this.recipe()?.id;
    const user = this.auth.currentUser();
    const value = this.ratingValue();

    // Validar os dados antes de enviar
    if (
      !recipeId ||
      !user ||
      this.recipe()?.authorId === user.userId ||
      value < 1 ||
      value > 5 ||
      this.ratingSaving() ||
      this.ratedUserId() === user.userId
    ) {
      return;
    }

    this.ratingSaving.set(true);
    this.ratingError.set('');
    this.ratingSuccess.set('');

    this.ratingService.create(recipeId, value).subscribe({
      next: () => {
        this.ratingSaving.set(false);
        this.ratedUserId.set(user.userId);

        this.ratingSuccess.set('Avaliação registada com sucesso!');

        // Atualizar a média e o número de avaliações
        this.refreshRecipe();
      },

      error: (err) => {
        console.error('Erro ao avaliar receita:', err);
        this.ratingSaving.set(false);

        if (err.status === 409) {
          this.ratedUserId.set(user.userId);
          this.ratingError.set('Já avaliaste esta receita. Só podes avaliar uma vez.');
        } else if (err.status === 401) {
          this.ratingError.set('Sessão expirada. Faz Login novamente.');
        } else {
          this.ratingError.set('Não foi possível registar a avaliação.');
        }
      },
    });
  }

  // Verificar se a receita está nos favoritos do utilizador
  loadFavoriteStatus(recipeId: number): void {
    if (!this.auth.currentUser()) {
      return;
    }

    this.favoriteLoading.set(true);
    this.favoriteReady.set(false);
    this.favoriteError.set('');

    this.favoriteService.getMine().subscribe({
      next: (favorites) => {
        // Procurar a receita na lista dos favoritos
        const exists = favorites.some((item) => item.id === recipeId);

        this.isFavorite.set(exists);
        this.favoriteReady.set(true);
        this.favoriteLoading.set(false);
      },
      error: (err) => {
        console.error('Erro ao consultar favoritos:', err);
        this.favoriteLoading.set(false);
        this.favoriteError.set('Não foi possível consultar os teus favoritos.');
      },
    });
  }

  // Adicionar ou remover a receita dos favoritos
  toggleFavorite(): void {
    const recipeId = this.recipe()?.id;

    // Impedir operações sem sessão ou enquanto carregamos
    if (!recipeId || !this.auth.currentUser() || !this.favoriteReady() || this.favoriteSaving()) {
      return;
    }

    this.favoriteSaving.set(true);
    this.favoriteError.set('');
    this.favoriteSuccess.set('');

    if (this.isFavorite()) {
      // A receita já é favorita: remover
      this.favoriteService.remove(recipeId).subscribe({
        next: () => {
          this.isFavorite.set(false);
          this.favoriteSaving.set(false);
          this.favoriteSuccess.set('Receita removida dos favoritos.');
        },
        error: (err) => {
          console.error('Erro ao remover favorito:', err);
          this.favoriteSaving.set(false);
          this.favoriteError.set('Não foi possível remover a receita dos favoritos.');
        },
      });
    } else {
      // A receita ainda não é favorita: adicionar
      this.favoriteService.add(recipeId).subscribe({
        next: () => {
          this.isFavorite.set(true);
          this.favoriteSaving.set(false);
          this.favoriteSuccess.set('Receita adicionada aos favoritos!');
        },
        error: (err) => {
          console.error('Erro ao adicionar favorito:', err);
          this.favoriteSaving.set(false);

          if (err.status === 409) {
            this.isFavorite.set(true);
            this.favoriteSuccess.set('Esta receita já estava nos teus favoritos.');
          } else if (err.status === 401) {
            this.favoriteError.set('Sessão expirada. Faz Login novamente.');
          } else {
            this.favoriteError.set('Não foi possível adicionar a receita aos favoritos.');
          }
        },
      });
    }
  }
}
