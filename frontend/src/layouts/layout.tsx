import { useState } from 'react'
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom'
import {
  Bell,
  BedDouble,
  CalendarDays,
  ChartNoAxesCombined,
  ChevronDown,
  CircleHelp,
  CreditCard,
  Gauge,
  Hotel,
  LayoutDashboard,
  LogOut,
  Menu,
  SlidersHorizontal,
  UsersRound,
  X
} from 'lucide-react'
import { useAuth } from '../lib/auth'

const staffNav = [
  ['Tableau de bord', '/staff', LayoutDashboard],
  ['Réservations', '/staff/reservations', CalendarDays],
  ['Chambres', '/staff/chambres', BedDouble],
  ['Planning', '/staff/planning', Gauge],
  ['Paiements', '/staff/paiements', CreditCard],
  ['Alertes', '/staff/alertes', Bell]
] as const

const adminNav = [
  ['Utilisateurs', '/admin/utilisateurs', UsersRound],
  ['Types de chambres', '/admin/types', Hotel],
  ['Tarification', '/admin/tarification', SlidersHorizontal],
  ['Rapports', '/admin/rapports', ChartNoAxesCombined]
] as const

export function Brand({ light = false }: { light?: boolean }) {
  return (
    <Link to="/" className={`brand ${light ? 'brand-light' : ''}`}>
      <span className="brand-icon">
        <Hotel size={20} />
      </span>
      <span>
        stayflow<span className="brand-period">.</span>
        <small>HOTEL MANAGEMENT</small>
      </span>
    </Link>
  )
}

function getInitials(name?: string): string {
  if (!name) return 'SF'
  const parts = name.trim().split(/\s+/)
  return parts.length >= 2 ? (parts[0][0] + parts[1][0]).toUpperCase() : name.slice(0, 2).toUpperCase()
}

export function StaffLayout() {
  const { user, logout } = useAuth()
  const [mobile, setMobile] = useState(false)
  const location = useLocation()
  const navigate = useNavigate()
  const todayFr = new Date().toLocaleDateString('fr-FR', { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' })

  return (
    <div className="app-shell">
      <aside className={`sidebar ${mobile ? 'sidebar-open' : ''}`}>
        <div className="sidebar-top">
          <Brand />
          <button className="mobile-close" onClick={() => setMobile(false)} aria-label="Fermer le menu">
            <X size={20} />
          </button>
        </div>
        <div className="workspace">
          <span className="workspace-icon">
            <Hotel size={18} />
          </span>
          <div>
            <strong>Maison Étoile</strong>
            <small>StayFlow</small>
          </div>
          <ChevronDown size={15} />
        </div>
        <div className="nav-label">ESPACE DE TRAVAIL</div>
        <nav className="side-nav">
          {staffNav.map(([label, path, Icon]) => (
            <NavLink
              key={path}
              end={path === '/staff'}
              to={path}
              onClick={() => setMobile(false)}
              className={({ isActive }) => (isActive ? 'active' : '')}
            >
              <Icon size={18} />
              <span>{label}</span>
            </NavLink>
          ))}
        </nav>
        {user?.role === 'Admin' && (
          <>
            <div className="nav-label admin-label">ADMINISTRATION</div>
            <nav className="side-nav">
              {adminNav.map(([label, path, Icon]) => (
                <NavLink key={path} to={path} onClick={() => setMobile(false)}>
                  <Icon size={18} />
                  <span>{label}</span>
                </NavLink>
              ))}
            </nav>
          </>
        )}
        <div className="sidebar-bottom">
          <div className="help-card">
            <div className="help-icon">
              <CircleHelp size={18} />
            </div>
            <strong>Besoin d’un coup de main ?</strong>
            <span>Consultez les alertes en cours.</span>
            <button onClick={() => navigate('/staff/alertes')}>
              Alertes <span>↗</span>
            </button>
          </div>
          <button
            className="profile"
            onClick={() => {
              logout()
              navigate('/login')
            }}
            title="Se déconnecter"
          >
            <span className="profile-avatar">{getInitials(user?.nomComplet || user?.email)}</span>
            <span>
              <strong>{user?.nomComplet || user?.email || 'Personnel'}</strong>
              <small>{user?.role === 'Admin' ? 'Administrateur' : 'Réceptionniste'} · Déconnexion</small>
            </span>
            <LogOut size={15} />
          </button>
        </div>
      </aside>
      <div className="main-shell">
        <header className="topbar">
          <button className="mobile-menu" onClick={() => setMobile(true)} aria-label="Ouvrir le menu">
            <Menu size={21} />
          </button>
          <div className="breadcrumbs">
            <span>Maison Étoile</span>
            <span>/</span>
            <strong>
              {location.pathname === '/staff'
                ? 'Tableau de bord'
                : decodeURI(location.pathname.split('/').pop() || 'Tableau de bord').replace(/^./, c => c.toUpperCase())}
            </strong>
          </div>
          <div className="top-actions">
            <span className="today">{todayFr}</span>
            <button className="icon-button" aria-label="Notifications" onClick={() => navigate('/staff/alertes')}>
              <Bell size={19} />
            </button>
            <span className="top-avatar">{getInitials(user?.nomComplet || user?.email)}</span>
          </div>
        </header>
        <main className="main-content">
          <Outlet />
        </main>
      </div>
    </div>
  )
}

export function PublicLayout() {
  const { user, logout } = useAuth()
  const spacePath = !user ? '/login' : user.role === 'Client' ? '/client' : '/staff'

  return (
    <div className="public-shell">
      <header className="public-header">
        <Brand />
        <nav>
          <Link to="/">Accueil</Link>
          <Link to="/chambres">Nos chambres</Link>
          <a href="/#experience">L’expérience</a>
        </nav>
        <div className="public-actions">
          <Link to={spacePath} className="public-login">
            {user ? 'Mon espace' : 'Connexion'}
          </Link>
          {user && (
            <button
              type="button"
              className="button button-secondary"
              onClick={logout}
              aria-label="Se déconnecter"
            >
              Déconnexion
            </button>
          )}
          <Link className="button button-primary" to="/chambres">
            Réserver un séjour <span>↗</span>
          </Link>
        </div>
      </header>
      <Outlet />
      <footer className="public-footer">
        <Brand />
        <span>StayFlow — Gestion hôtelière.</span>
        <span>© 2026 Maison Étoile</span>
      </footer>
    </div>
  )
}

export function ClientLayout() {
  const { logout } = useAuth()
  const navigate = useNavigate()

  return (
    <div className="client-shell">
      <header className="client-header">
        <Brand />
        <nav>
          <NavLink end to="/client">
            Mes réservations
          </NavLink>
          <NavLink to="/client/fidelite">Fidélité</NavLink>
          <NavLink to="/client/profil">Mon profil</NavLink>
        </nav>
        <button
          type="button"
          className="icon-button"
          aria-label="Se déconnecter"
          onClick={() => {
            logout()
            navigate('/')
          }}
        >
          <LogOut size={18} />
        </button>
      </header>
      <main className="client-content">
        <Outlet />
      </main>
    </div>
  )
}
