export type AdminActionRunner = (
  action: () => Promise<unknown>,
  successMessage: string,
  refresh?: () => Promise<void>,
) => Promise<void>;

export interface AdminTabProps {
  runAction: AdminActionRunner;
  setError: (message: string) => void;
}
