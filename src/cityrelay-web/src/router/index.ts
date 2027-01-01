import { createRouter, createWebHistory, type RouteRecordRaw } from 'vue-router'
import { useAuthStore } from '@/stores/auth'

const routes: RouteRecordRaw[] = [
  {
    path: '/login',
    name: 'login',
    component: () => import('@/views/LoginView.vue'),
    meta: { public: true, title: '登录' }
  },
  {
    path: '/register',
    name: 'register',
    component: () => import('@/views/RegisterView.vue'),
    meta: { public: true, title: '注册' }
  },
  {
    path: '/',
    component: () => import('@/layouts/AppLayout.vue'),
    children: [
      {
        path: '',
        name: 'home',
        component: () => import('@/views/HomeView.vue'),
        meta: { title: '工作台' }
      },
      {
        path: 'profile',
        name: 'profile',
        component: () => import('@/views/ProfileView.vue'),
        meta: { title: '个人资料' }
      },
      {
        path: 'driver',
        name: 'driver-profile',
        component: () => import('@/views/driver/DriverProfileView.vue'),
        meta: { title: '司机档案' }
      },
      {
        path: 'driver/certificates',
        name: 'driver-certificates',
        component: () => import('@/views/driver/DriverCertificatesView.vue'),
        meta: { title: '司机证件' }
      },
      {
        path: 'vehicles',
        name: 'vehicles',
        component: () => import('@/views/vehicle/VehicleListView.vue'),
        meta: { title: '我的车辆' }
      },
      {
        path: 'vehicles/certificates',
        name: 'vehicle-certificates',
        component: () => import('@/views/vehicle/VehicleCertificatesView.vue'),
        meta: { title: '车辆证件' }
      },
      {
        path: 'vehicles/:vehicleId(\\d+)',
        name: 'vehicle-detail',
        component: () => import('@/views/vehicle/VehicleDetailView.vue'),
        meta: { title: '车辆详情' }
      },
      {
        path: 'freights',
        name: 'freight-mine',
        component: () => import('@/views/freight/FreightMineView.vue'),
        meta: { title: '我的货源' }
      },
      {
        path: 'freights/new',
        name: 'freight-create',
        component: () => import('@/views/freight/FreightEditView.vue'),
        meta: { title: '发布货源' }
      },
      {
        path: 'freights/:freightId(\\d+)',
        name: 'freight-detail',
        component: () => import('@/views/freight/FreightDetailView.vue'),
        meta: { title: '货源详情' }
      },
      {
        path: 'freights/:freightId(\\d+)/edit',
        name: 'freight-edit',
        component: () => import('@/views/freight/FreightEditView.vue'),
        meta: { title: '修改货源' }
      },
      {
        path: 'browse',
        name: 'freight-browse',
        component: () => import('@/views/browse/FreightBrowseView.vue'),
        meta: { title: '货源浏览' }
      },
      {
        path: 'browse/:freightId(\\d+)',
        name: 'freight-browse-detail',
        component: () => import('@/views/browse/FreightBrowseDetailView.vue'),
        meta: { title: '货源详情' }
      },
      {
        path: 'quotations/:quotationId(\\d+)',
        name: 'quotation-detail',
        component: () => import('@/views/quotation/QuotationDetailView.vue'),
        meta: { title: '报价详情' }
      },
      {
        path: 'deals/:dealId(\\d+)',
        name: 'deal-detail',
        component: () => import('@/views/deal/DealDetailView.vue'),
        meta: { title: '成交详情' }
      },
      {
        path: 'files',
        name: 'files',
        component: () => import('@/views/file/FileListView.vue'),
        meta: { title: '我的文件' }
      }
    ]
  },
  // 后台管理独立登录页与独立布局：不进入普通端 AppLayout，不展示司机/货主菜单。
  {
    path: '/admin/login',
    name: 'admin-login',
    component: () => import('@/views/admin/AdminLoginView.vue'),
    meta: { public: true, title: '后台登录' }
  },
  {
    path: '/admin',
    component: () => import('@/layouts/AdminLayout.vue'),
    meta: { requiresAdmin: true },
    children: [
      {
        path: '',
        name: 'admin',
        component: () => import('@/views/admin/AdminIndexView.vue'),
        meta: { title: '后台管理' }
      },
      {
        path: 'users',
        name: 'admin-users',
        component: () => import('@/views/admin/AdminUsersView.vue'),
        meta: { title: '用户管理' }
      },
      {
        path: 'drivers',
        name: 'admin-drivers',
        component: () => import('@/views/admin/AdminDriversView.vue'),
        meta: { title: '司机管理' }
      },
      {
        path: 'freights',
        name: 'admin-freights',
        component: () => import('@/views/admin/AdminFreightsView.vue'),
        meta: { title: '货源管理' }
      },
      {
        path: 'deals',
        name: 'admin-deals',
        component: () => import('@/views/admin/AdminDealsView.vue'),
        meta: { title: '订单管理' }
      },
      {
        path: 'audits',
        redirect: '/admin'
      },
      {
        path: 'audits/vehicle',
        name: 'admin-vehicle-audit',
        component: () => import('@/views/admin/AdminVehicleAuditView.vue'),
        meta: { title: '车辆审核' }
      },
      {
        path: 'audits/driver',
        name: 'admin-driver-audit',
        component: () => import('@/views/admin/AdminDriverAuditView.vue'),
        meta: { title: '司机审核' }
      },
      {
        path: 'audits/driver-certificates',
        name: 'admin-driver-certificate-audit',
        component: () => import('@/views/admin/AdminDriverCertificateAuditView.vue'),
        meta: { title: '司机证件审核' }
      },
      {
        path: 'audits/vehicle-certificates',
        name: 'admin-vehicle-certificate-audit',
        component: () => import('@/views/admin/AdminVehicleCertificateAuditView.vue'),
        meta: { title: '车辆证件审核' }
      },
      {
        path: 'audits/deal-close',
        name: 'admin-deal-close-audit',
        component: () => import('@/views/admin/AdminDealCloseAuditView.vue'),
        meta: { title: '成交解除审核' }
      },
      {
        path: 'audit-switches',
        name: 'admin-audit-switches',
        component: () => import('@/views/admin/AdminAuditSwitchesView.vue'),
        meta: { title: '审核开关' }
      },
      {
        path: 'files',
        name: 'admin-files',
        component: () => import('@/views/admin/AdminFilesView.vue'),
        meta: { title: '文件管理' }
      },
      {
        path: 'rbac',
        name: 'admin-rbac',
        component: () => import('@/views/admin/AdminRbacView.vue'),
        meta: { title: '角色权限' }
      },
      {
        path: 'configs',
        name: 'admin-configs',
        component: () => import('@/views/admin/AdminConfigView.vue'),
        meta: { title: '系统配置' }
      },
      {
        path: 'audit-logs',
        name: 'admin-audit-logs',
        component: () => import('@/views/admin/AdminAuditLogView.vue'),
        meta: { title: '审计日志' }
      }
    ]
  },
  {
    path: '/:pathMatch(.*)*',
    name: 'not-found',
    component: () => import('@/views/NotFoundView.vue'),
    meta: { public: true, title: '页面不存在' }
  }
]

const router = createRouter({
  history: createWebHistory(),
  routes,
  scrollBehavior: () => ({ top: 0 })
})

router.beforeEach(async (to) => {
  const auth = useAuthStore()
  const isPublic = to.meta.public === true

  // 后台独立登录页：已登录且具备后台权限的管理员直接进入后台。
  if (to.name === 'admin-login') {
    if (auth.isAuthenticated) {
      await auth.loadPermissions()
      if (auth.hasAdminAccess) {
        return { path: '/admin' }
      }
    }
    return true
  }

  if (isPublic && auth.isAuthenticated && (to.name === 'login' || to.name === 'register')) {
    return { path: '/' }
  }

  // 后台管理页面：未登录或无后台权限一律回到后台独立登录页。
  if (to.matched.some((record) => record.meta.requiresAdmin === true)) {
    if (!auth.isAuthenticated) {
      return { path: '/admin/login', query: { redirect: to.fullPath } }
    }
    await auth.loadPermissions()
    if (!auth.hasAdminAccess) {
      return { path: '/admin/login', query: { redirect: to.fullPath, forbidden: '1' } }
    }
    return true
  }

  if (!isPublic && !auth.isAuthenticated) {
    return { path: '/login', query: { redirect: to.fullPath } }
  }
  return true
})

router.afterEach((to) => {
  const title = typeof to.meta.title === 'string' ? to.meta.title : ''
  document.title = title ? `${title} - 城际物流平台` : '城际物流平台'
})

export default router
