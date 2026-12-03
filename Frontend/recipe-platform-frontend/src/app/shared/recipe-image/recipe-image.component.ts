import { Component, computed, input } from '@angular/core';
import { isRecipeImageUrl } from './recipe-image-url';

@Component({
  selector: 'app-recipe-image',
  standalone: true,
  templateUrl: './recipe-image.component.html',
  styleUrl: './recipe-image.component.css',
})
export class RecipeImageComponent {
  readonly imageUrl = input<string | null | undefined>(null);
  readonly recipeTitle = input('');
  readonly eager = input(false);
  readonly fallback = '/images/recipes/placeholder.svg';

  // Se não existir imagem válida, mostrar a imagem predefinida.
  readonly source = computed(() => {
    const url = this.imageUrl()?.trim() ?? '';
    return isRecipeImageUrl(url) ? url : this.fallback;
  });

  // Também funciona quando a fotografia foi removida do endereço original.
  useFallback(event: Event): void {
    const image = event.target as HTMLImageElement;
    if (image.getAttribute('src') !== this.fallback) {
      image.src = this.fallback;
    }
  }
}
