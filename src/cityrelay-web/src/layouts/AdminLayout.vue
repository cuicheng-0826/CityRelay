<template>
  <el-container class="layout-root">
    <el-aside width="220px" class="layout-aside">
      <div class="layout-logo">城际物流平台 · 后台</div>
      <el-menu :default-active="activeMenu" router class="layout-menu">
        <el-menu-item v-if="auth.hasPermission(PermissionCodes.RbacManage)" index="/admin/users">
          <el-icon><User /></el-icon>
          <span>用户管理</span>
        </el-menu-item>
        <el-menu-item v-if="auth.hasPermission(PermissionCodes.DriverAudit)" index="/admin/drivers">
          <el-icon><Avatar /></el-icon>
          <span>司机管理</span>
        </el-menu-item>
        <el-menu-item v-if="auth.hasPermission(PermissionCodes.FreightAudit)" index="/admin/freights">
          <el-icon><Box /></el-icon>
          <span>货源管理</span>
        </el-menu-item>
        <el-menu-item v-if="auth.hasPermission(PermissionCodes.DealManage)" index="/admin/deals">
          <el-icon><Tickets /></el-icon>
          <span>订单管理</span>
        </el-menu-item>
        <el-sub-menu v-if="canViewAudits" index="/admin/audits-menu">
          <template #title>
            <el-icon><Checked /></el-icon>
            <span>审核管理</span>
          </template>
          <el-menu-item
            v-if="auth.hasPermission(PermissionCodes.VehicleAudit)"
            index="/admin/audits/vehicle"
          >车辆审核</el-menu-item>
          <el-menu-item
            v-if="auth.hasPermission(PermissionCodes.DriverAudit)"
            index="/admin/audits/driver"
          >司机审核</el-menu-item>
          <el-menu-item
            v-if="auth.hasPermission(PermissionCodes.DriverAudit)"
            index="/admin/audits/driver-certificates"
          >司机证件审核</el-menu-item>
          <el-menu-item
            v-if="auth.hasPermission(PermissionCodes.VehicleAudit)"
            index="/admin/audits/vehicle-certificates"
          >车辆证件审核</el-menu-item>
          <el-menu-item
            v-if="auth.hasPermission(PermissionCodes.DealManage)"
            index="/admin/audits/deal-close"
          >成交解除审核</el-menu-item>
        </el-sub-menu>
        <el-menu-item v-if="auth.hasPermission(PermissionCodes.FileManage)" index="/admin/files">
          <el-icon><FolderOpened /></el-icon>
          <span>文件管理</span>
        </el-menu-item>
        <el-menu-item v-if="auth.hasPermission(PermissionCodes.RbacManage)" index="/admin/rbac">
          <el-icon><Key /></el-icon>
          <span>角色权限</span>
        </el-menu-item>
        <el-sub-menu
          v-if="auth.hasPermission(PermissionCodes.SystemConfigManage)"
          index="/admin/configs-menu"
        >
          <template #title>
            <el-icon><Setting /></el-icon>
            <span>系统配置</span>
          </template>
          <el-menu-item index="/admin/configs">系统配置</el-menu-item>
          <el-menu-item index="/admin/audit-switches">审核开关</el-menu-item>
        </el-sub-menu>
        <el-menu-item v-if="auth.hasPermission(PermissionCodes.AuditLogView)" index="/admin/audit-logs">
          <el-icon><Document /></el-icon>
          <span>审计日志</span>
        </el-menu-item>
      </el-menu>
    </el-aside>

    <el-container>
      <el-header class="layout-header">
        <div class="layout-title">{{ pageTitle }}</div>
        <el-dropdown @command="handleCommand">
          <span class="layout-user">
            <el-icon><UserFilled /></el-icon>
            <span>{{ auth.user?.nickname ?? '未登录' }}</span>
            <el-icon><ArrowDown /></el-icon>
          </span>
          <template #dropdown>
            <el-dropdown-menu>
              <el-dropdown-item command="logout">退出登录</el-dropdown-item>
            </el-dropdown-menu>
          </template>
        </el-dropdown>
      </el-header>

      <el-main class="layout-main">
        <router-view />
      </el-main>
    </el-container>
  </el-container>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ElMessageBox } from 'element-plus'
import { useAuthStore } from '@/stores/auth'
import { PermissionCodes } from '@/types/enums'

const route = useRoute()
const router = useRouter()
const auth = useAuthStore()

const pageTitle = computed(() => {
  if (route.name === 'admin') {
    return '后台管理'
  }
  return typeof route.meta.title === 'string' ? route.meta.title : ''
})

const canViewAudits = computed(() =>
  auth.hasAnyPermission([
    PermissionCodes.VehicleAudit,
    PermissionCodes.DriverAudit,
    PermissionCodes.DealManage
  ])
)

const activeMenu = computed(() => {
  const path = route.path
  if (path.startsWith('/admin/users')) {
    return '/admin/users'
  }
  if (path.startsWith('/admin/drivers')) {
    return '/admin/drivers'
  }
  if (path.startsWith('/admin/freights')) {
    return '/admin/freights'
  }
  if (path.startsWith('/admin/deals')) {
    return '/admin/deals'
  }
  if (path.startsWith('/admin/audits/')) {
    return path
  }
  if (path.startsWith('/admin/audit-switches')) {
    return '/admin/audit-switches'
  }
  if (path.startsWith('/admin/files')) {
    return '/admin/files'
  }
  if (path.startsWith('/admin/rbac')) {
    return '/admin/rbac'
  }
  if (path.startsWith('/admin/configs')) {
    return '/admin/configs'
  }
  if (path.startsWith('/admin/audit-logs')) {
    return '/admin/audit-logs'
  }
  return path
})

async function handleCommand(command: string): Promise<void> {
  if (command === 'logout') {
    try {
      await ElMessageBox.confirm('确认退出后台登录吗？', '退出登录', { type: 'warning' })
    } catch {
      return
    }
    await auth.logout()
    await router.push('/admin/login')
  }
}
</script>

<style scoped>
.layout-root {
  height: 100vh;
}

.layout-aside {
  background-color: #ffffff;
  border-right: 1px solid var(--cr-border);
  display: flex;
  flex-direction: column;
  overflow-y: auto;
}

.layout-logo {
  height: 56px;
  line-height: 56px;
  padding-left: 20px;
  font-size: 16px;
  font-weight: 600;
  color: var(--cr-text);
  border-bottom: 1px solid var(--cr-border);
}

.layout-menu {
  border-right: none;
  flex: 1;
}

.layout-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  background-color: #ffffff;
  border-bottom: 1px solid var(--cr-border);
  height: 56px;
}

.layout-title {
  font-size: 16px;
  font-weight: 600;
}

.layout-user {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  cursor: pointer;
  color: var(--cr-text-secondary);
  outline: none;
}

.layout-main {
  padding: 20px;
  overflow-y: auto;
}
</style>
