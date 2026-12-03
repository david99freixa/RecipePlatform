// Imagens locais do Seed ou endereços HTTPS sem credenciais.
export function isRecipeImageUrl(value: string): boolean {
  const url = value.trim();
  if (!url || url.length > 2048) return false;
  if (/^\/images\/recipes\/[a-z0-9-]+\.webp$/.test(url)) return true;
  if (!/^https:\/\//i.test(url) || /\s|\\/.test(url)) return false;
  try {
    const parsed = new URL(url);
    return parsed.protocol === 'https:' && !!parsed.hostname &&
      !parsed.username && !parsed.password;
  } catch {
    return false;
  }
}
