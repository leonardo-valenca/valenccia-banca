import { HttpErrorResponse } from '@angular/common/http';

export const DEFAULT_ERROR_MESSAGE = 'Não foi possível concluir a operação. Tente novamente.';

export const TOO_MANY_REQUESTS_MESSAGE =
  'Muitas tentativas em pouco tempo. Aguarde um minuto e tente novamente.';

export const FORBIDDEN_MESSAGE = 'Você não tem permissão para realizar esta ação.';

/** ValidationProblem responses carry errors as { [code]: string[] }; this returns the first message. */
export function extractErrorMessage(error: unknown, fallback = DEFAULT_ERROR_MESSAGE): string {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 429) {
      return TOO_MANY_REQUESTS_MESSAGE;
    }

    if (error.status === 403) {
      return FORBIDDEN_MESSAGE;
    }

    const problemErrors = error.error?.errors as Record<string, string[]> | undefined;
    const firstKey = problemErrors ? Object.keys(problemErrors)[0] : undefined;

    if (firstKey && problemErrors?.[firstKey]?.[0]) {
      return problemErrors[firstKey][0];
    }
  }

  return fallback;
}
