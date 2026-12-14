import { HttpErrorResponse } from '@angular/common/http';

// Lê os formatos de erro da nossa API: ProblemDetails (errors/title) e { mensagem }
export function mensagemDeErro(erro: unknown): string {
  if (erro instanceof HttpErrorResponse) {
    const corpo = (typeof erro.error === 'object' ? erro.error : null) as {
      errors?: Record<string, string[]>;
      mensagem?: string;
      title?: string;
    } | null;

    if (erro.status === 401) return corpo?.mensagem ?? 'Sua sessão expirou. Entre novamente.';
    if (erro.status === 403) return 'Você não tem permissão para esta ação.';
    if (erro.status === 429) return 'Muitas tentativas. Aguarde um minuto e tente de novo.';
    if (erro.status === 0 || erro.status === 504 || typeof erro.error === 'string') {
      return 'Não foi possível conectar à API. Ela está rodando?';
    }

    if (corpo?.errors) return Object.values(corpo.errors).flat().join(' ');
    if (corpo?.mensagem) return corpo.mensagem;
    if (corpo?.title) return corpo.title;
  }
  return 'Ocorreu um erro inesperado.';
}
