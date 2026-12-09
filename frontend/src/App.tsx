import { Navigate, Route, Routes, Link } from 'react-router-dom'
import { ClientLayout, PublicLayout, StaffLayout } from './layouts/layout'
import { useAuth } from './lib/auth'
import { Home, SearchRooms, RoomDetail, Booking } from './pages/Public'
import { Dashboard } from './pages/Dashboard'
import { Alerts, Payments, Planning, Reservations, Rooms } from './pages/Staff'
import { Login, ReservationForm } from './pages/Forms'
import { Pricing, Reports, RoomTypes, Users } from './pages/Admin'
import { ClientHome, Loyalty, Profile } from './pages/Client'
import type { Role } from './types'

function RequireRole({ allowed, children }: { allowed: Role[]; children: React.ReactNode }) {
  const { user } = useAuth()
  if (!user) return <Navigate to="/login" replace />
  if (!allowed.includes(user.role)) return <Navigate to="/acces-refuse" replace />
  return <>{children}</>
}

function AccessDenied() {
  return (
    <main className="public-page booking-page">
      <div className="public-page-heading">
        <span className="eyebrow">ACCÈS REFUSÉ (403)</span>
        <h1>Accès non autorisé.</h1>
        <p>Votre rôle ne permet pas d’accéder à cette ressource.</p>
        <div style={{ marginTop: 16 }}>
          <Link to="/" className="button button-primary">
            Retour à l’accueil
          </Link>
        </div>
      </div>
    </main>
  )
}

export function App() {
  return (
    <Routes>
      <Route element={<PublicLayout />}>
        <Route index element={<Home />} />
        <Route path="chambres" element={<SearchRooms />} />
        <Route path="recherche" element={<SearchRooms />} />
        <Route path="login" element={<Login />} />
        <Route path="register" element={<Login initialMode="register" />} />
        <Route path="acces-refuse" element={<AccessDenied />} />
        <Route path="chambres/:id" element={<RoomDetail />} />
        <Route path="chambre/:id" element={<RoomDetail />} />
        <Route path="reservation/:id" element={<Booking />} />
      </Route>

      <Route
        path="client"
        element={
          <RequireRole allowed={['Client']}>
            <ClientLayout />
          </RequireRole>
        }
      >
        <Route index element={<ClientHome />} />
        <Route path="reservations" element={<ClientHome />} />
        <Route path="reservations/:id" element={<ClientHome />} />
        <Route path="fidelite" element={<Loyalty />} />
        <Route path="profil" element={<Profile />} />
      </Route>

      <Route
        path="staff"
        element={
          <RequireRole allowed={['Receptionniste', 'Admin']}>
            <StaffLayout />
          </RequireRole>
        }
      >
        <Route index element={<Dashboard />} />
        <Route path="reservations" element={<Reservations />} />
        <Route path="reservations/nouvelle" element={<ReservationForm />} />
        <Route path="reservations/nouveau" element={<ReservationForm />} />
        <Route path="reservations/:id" element={<ReservationForm />} />
        <Route path="checkin-out" element={<Planning />} />
        <Route path="chambres" element={<Rooms />} />
        <Route path="planning" element={<Planning />} />
        <Route path="paiements" element={<Payments />} />
        <Route path="alertes" element={<Alerts />} />
      </Route>

      <Route
        path="admin"
        element={
          <RequireRole allowed={['Admin']}>
            <StaffLayout />
          </RequireRole>
        }
      >
        <Route index element={<Navigate to="utilisateurs" replace />} />
        <Route path="utilisateurs" element={<Users />} />
        <Route path="users" element={<Users />} />
        <Route path="room-types" element={<RoomTypes />} />
        <Route path="pricing" element={<Pricing />} />
        <Route path="reports" element={<Reports />} />
        <Route path="types" element={<RoomTypes />} />
        <Route path="rooms" element={<Rooms />} />
        <Route path="tarification" element={<Pricing />} />
        <Route path="rapports" element={<Reports />} />
      </Route>

      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}
