import { Suspense, lazy } from 'react';
import { Navigate, Route, Routes } from 'react-router-dom';
import { ProtectedRoute } from './components/ProtectedRoute';
import { CartProvider } from './contexts/CartContext';
import { useAuth } from './contexts/AuthContext';
import { LoginPage } from './pages/LoginPage';
import { UnauthorizedPage } from './pages/UnauthorizedPage';

const AdminLayout = lazy(() =>
  import('./components/admin/AdminLayout').then((m) => ({ default: m.AdminLayout }))
);
const AdminDashboardPage = lazy(() =>
  import('./pages/admin/AdminDashboardPage').then((m) => ({ default: m.AdminDashboardPage }))
);
const AdminDealersPage = lazy(() =>
  import('./pages/admin/AdminDealersPage').then((m) => ({ default: m.AdminDealersPage }))
);
const AdminProductsPage = lazy(() =>
  import('./pages/admin/AdminProductsPage').then((m) => ({ default: m.AdminProductsPage }))
);
const AdminBrandsAndCategoriesPage = lazy(() =>
  import('./pages/admin/AdminBrandsAndCategoriesPage').then((m) => ({
    default: m.AdminBrandsAndCategoriesPage
  }))
);
const AdminOrdersPage = lazy(() =>
  import('./pages/admin/AdminOrdersPage').then((m) => ({ default: m.AdminOrdersPage }))
);
const AdminShipmentsPage = lazy(() =>
  import('./pages/admin/AdminShipmentsPage').then((m) => ({ default: m.AdminShipmentsPage }))
);

const DealerLayout = lazy(() =>
  import('./components/dealer/DealerLayout').then((m) => ({ default: m.DealerLayout }))
);
const DealerDashboardPage = lazy(() =>
  import('./pages/dealer/DealerDashboardPage').then((m) => ({ default: m.DealerDashboardPage }))
);
const DealerCatalogPage = lazy(() =>
  import('./pages/dealer/DealerCatalogPage').then((m) => ({ default: m.DealerCatalogPage }))
);
const DealerCartPage = lazy(() =>
  import('./pages/dealer/DealerCartPage').then((m) => ({ default: m.DealerCartPage }))
);
const DealerOrdersPage = lazy(() =>
  import('./pages/dealer/DealerOrdersPage').then((m) => ({ default: m.DealerOrdersPage }))
);

function PageLoader() {
  return (
    <div className="flex min-h-screen items-center justify-center p-6">
      <div
        className="border px-6 py-4 text-sm font-medium shadow-sm"
        style={{
          backgroundColor: 'var(--bg-surface)',
          borderColor: 'var(--border-color)',
          borderRadius: 'var(--radius-card)'
        }}
      >
        Yükleniyor...
      </div>
    </div>
  );
}

function HomeRedirect() {
  const { user, isLoading } = useAuth();

  if (isLoading) {
    return <PageLoader />;
  }

  if (!user) {
    return <Navigate to="/login" replace />;
  }

  return <Navigate to={user.role === 'Admin' ? '/admin' : '/dealer'} replace />;
}

export default function App() {
  return (
    <Suspense fallback={<PageLoader />}>
      <Routes>
        <Route path="/" element={<HomeRedirect />} />
        <Route path="/login" element={<LoginPage />} />
        <Route path="/unauthorized" element={<UnauthorizedPage />} />

        <Route
          path="/admin"
          element={
            <ProtectedRoute allowedRoles={['Admin']}>
              <AdminLayout />
            </ProtectedRoute>
          }
        >
          <Route index element={<AdminDashboardPage />} />
          <Route path="dealers" element={<AdminDealersPage />} />
          <Route path="products" element={<AdminProductsPage />} />
          <Route path="brands" element={<AdminBrandsAndCategoriesPage />} />
          <Route path="orders" element={<AdminOrdersPage />} />
          <Route path="shipments" element={<AdminShipmentsPage />} />
        </Route>

        <Route
          path="/dealer"
          element={
            <ProtectedRoute allowedRoles={['Dealer']}>
              <CartProvider>
                <DealerLayout />
              </CartProvider>
            </ProtectedRoute>
          }
        >
          <Route index element={<DealerDashboardPage />} />
          <Route path="products" element={<DealerCatalogPage />} />
          <Route path="cart" element={<DealerCartPage />} />
          <Route path="orders" element={<DealerOrdersPage />} />
        </Route>

        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </Suspense>
  );
}
