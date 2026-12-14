import { HttpErrorResponse } from '@angular/common/http';

// Lê os formatos de erro da nossa API: ProblemDetails (errors/title) e { mensagem }
export function mensagemDeErro(erro: unknown): string {
  if (erro instanceof HttpErrorResponse) {
    if (erro.status === 0 || erro.status === 504 || typeof erro.error === 'string') {
      return 'Não foi possível conectar à API. Ela está rodando na porta 5000?';
    }

    const corpo = erro.error as {
      errors?: Record<string, string[]>;
      mensagem?: string;
      title?: string;
    } | null;

    if (corpo?.errors) return Object.values(corpo.errors).flat().join(' ');
    if (corpo?.mensagem) return corpo.mensagem;
    if (corpo?.title) return corpo.title;
  }
  return 'Ocorreu um erro inesperado.';
}
