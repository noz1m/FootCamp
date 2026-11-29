import { Link } from 'react-router';
import { useI18n } from '@/shared/i18n/I18nProvider';
import { useDocumentTitle } from '@/shared/hooks/useDocumentTitle';
import { prefersReducedMotion, themePath, type Theme } from '@/shared/theme/theme';
import { LangSwitch, LogoMark, ModeToggle } from '@/app/shell/Header';

// цвет точки = акцент подтемы (как во вкладках шапки)
const SPORTS: { theme: Theme; key: 'theme.football' | 'theme.basketball' | 'theme.volleyball' | 'theme.tennis'; dot: string }[] = [
  { theme: 'football', key: 'theme.football', dot: '#3DDC84' },
  { theme: 'basketball', key: 'theme.basketball', dot: '#FF7A1A' },
  { theme: 'volleyball', key: 'theme.volleyball', dot: '#FFD23F' },
  { theme: 'tennis-grass', key: 'theme.tennis', dot: '#D4FF3A' },
];

const GAMES: { theme: Theme; name: string; modes: string; dot: string }[] = [
  { theme: 'cs2', name: 'CS2', modes: 'PREMIER · FACEIT · WINGMAN', dot: '#FFB020' },
  { theme: 'dota2', name: 'DOTA 2', modes: 'RANKED · TURBO · CAPTAINS', dot: '#E8432E' },
];

// Экран-развилка (макет «Развилка — выбор вселенной»): открывается на `/` всегда.
export function GatePage() {
  const { t } = useI18n();
  useDocumentTitle('StadiumHub');
  const animate = !prefersReducedMotion();

  return (
    <div className="gate" data-mode="dark" data-universe="sport" data-theme="football">
      <header className="gate-top">
        <span className="flex items-center gap-2.5 text-ink">
          <LogoMark universe="sport" size={36} />
          <span className="logo-word text-[19px]">StadiumHub</span>
        </span>
        <div className="flex items-center gap-2">
          <ModeToggle />
          <LangSwitch />
        </div>
      </header>

      <main className="gate-halves">
        <section className="gate-half" data-universe="sport" data-theme="football" aria-labelledby="gate-sport">
          <div className="gate-mosaic" aria-hidden>
            <img src="/img/design/football-hero.jpg" alt="" />
            <img src="/img/design/basketball-hero.jpg" alt="" style={{ objectPosition: '75% 30%' }} />
            <img src="/img/design/volleyball-1.jpg" alt="" />
            <img src="/img/design/tennis-clay-hero.jpg" alt="" />
          </div>
          <div className="gate-scrim" aria-hidden />
          <div className="gate-body">
            <span className="gate-kicker">{t('gate.sport.kicker2')}</span>
            <h1 id="gate-sport" className="display gate-title">
              {t('gate.sport.title')}
            </h1>
            <p className="gate-lead">{t('gate.sport.text')}</p>
            <nav aria-label={t('gate.sport.title')} className="gate-sports">
              {SPORTS.map((s) => (
                <Link key={s.theme} to={themePath(s.theme)} viewTransition={animate} className="gate-sport" style={{ ['--dot' as string]: s.dot }}>
                  <span className="dot" aria-hidden />
                  {t(s.key)}
                </Link>
              ))}
              <Link to={themePath('football', '/venues')} viewTransition={animate} className="gate-sport gate-sport-all">
                {t('gate.sport.all')}
              </Link>
            </nav>
          </div>
        </section>

        <section className="gate-half" data-universe="esports" data-theme="cs2" aria-labelledby="gate-esports">
          <img className="gate-bg" src="/img/design/esports-gate.jpg" alt="" style={{ objectPosition: '60% center' }} />
          <div className="gate-scrim" aria-hidden />
          <div className="gate-body">
            <span className="gate-kicker">{t('gate.esports.kicker2')}</span>
            <h2 id="gate-esports" className="display gate-title">
              {t('universe.esports')}
            </h2>
            <p className="gate-lead">{t('gate.esports.text')}</p>
            <nav aria-label={t('universe.esports')} className="gate-games">
              {GAMES.map((g) => (
                <Link key={g.theme} to={themePath(g.theme)} viewTransition={animate} className="gate-game" style={{ ['--dot' as string]: g.dot }}>
                  <strong>{g.name}</strong>
                  <span>{g.modes}</span>
                </Link>
              ))}
            </nav>
          </div>
        </section>
      </main>
    </div>
  );
}
