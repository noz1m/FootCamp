import { createContext, useCallback, useContext, useLayoutEffect, useMemo, useState, type ReactNode } from 'react';
import {
  applyMode,
  applyTheme,
  DEFAULT_THEME,
  readSavedChoice,
  readSavedMode,
  universeOf,
  type Mode,
  type Theme,
  type Universe,
} from './theme';

interface ThemeState {
  universe: Universe;
  theme: Theme;
  mode: Mode;
  hasChoice: boolean;
  setTheme: (theme: Theme, persist?: boolean) => void;
  toggleMode: () => void;
}

const ThemeContext = createContext<ThemeState | null>(null);

export function ThemeProvider({ children }: { children: ReactNode }) {
  const saved = useMemo(() => readSavedChoice(), []);
  const [theme, setThemeState] = useState<Theme>(() => saved?.theme ?? DEFAULT_THEME.sport);
  const [hasChoice, setHasChoice] = useState<boolean>(() => saved !== null);
  const [mode, setMode] = useState<Mode>(() => readSavedMode());

  const universe = universeOf(theme);

  useLayoutEffect(() => {
    applyTheme(universe, theme, hasChoice);
  }, [universe, theme, hasChoice]);

  useLayoutEffect(() => {
    applyMode(mode);
  }, [mode]);

  const setTheme = useCallback((next: Theme, persist = true) => {
    setThemeState(next);
    if (persist) setHasChoice(true);
    applyTheme(universeOf(next), next, persist);
  }, []);

  const toggleMode = useCallback(() => {
    setMode((prev) => {
      const next: Mode = prev === 'dark' ? 'light' : 'dark';
      applyMode(next);
      return next;
    });
  }, []);

  const value = useMemo<ThemeState>(
    () => ({ universe, theme, mode, hasChoice, setTheme, toggleMode }),
    [universe, theme, mode, hasChoice, setTheme, toggleMode],
  );

  return <ThemeContext.Provider value={value}>{children}</ThemeContext.Provider>;
}

export function useTheme() {
  const ctx = useContext(ThemeContext);
  if (!ctx) throw new Error('useTheme must be used within ThemeProvider');
  return ctx;
}
