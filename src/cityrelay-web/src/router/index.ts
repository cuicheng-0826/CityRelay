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
      },
      {
        path: 'admin',
        name: 'admin',
        component: () => import('@/views/admin/AdminPlaceholderView.vue'),
        meta: { title: '后台管理' }
      },
      {
        path: 'admin/:module',
        name: 'admin-module',
        component: () => import('@/views/admin/AdminPlaceholderView.vue'),
        meta: { title: '后台管理' }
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

router.beforeEach((to) => {
  const auth = useAuthStore()
  const isPublic = to.meta.public === true

  if (isPublic && auth.isAuthenticated && (to.name === 'login' || to.name === 'register')) {
    return { path: '/' }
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
