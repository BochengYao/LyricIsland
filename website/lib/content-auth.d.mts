export function authorizeContent(
  request: Request, digest: string,
  isAdmin: (request: Request) => Promise<boolean>, sameOrigin: (request: Request) => boolean
): Promise<boolean>;
