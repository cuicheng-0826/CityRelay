<template>
  <div class="page-container">
    <div class="page-card">
      <el-alert
        v-if="auth.permissionsLoaded && !hasAnyAdminPermission"
        type="warning"
        :closable="false"
        title="当前账号暂无可访问的后台管理页面，请联系平台管理员分配审核、货源、文件、角色权限、系统配置或审计日志权限。"
      />
      <div v-else-if="!auth.permissionsLoaded" class="empty-tip">正在加载权限…</div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { PermissionCodes } from '@/types/enums'

const router = useRouter()
const auth = useAuthStore()

const adminEntries: Array<{ path: string; codes: readonly string[] }> = [
  { path: '/admin/users', codes: [PermissionCodes.RbacManage] },
  { path: '/admin/drivers', codes: [PermissionCodes.DriverAudit] },
  { path: '/admin/freights', codes: [PermissionCodes.FreightAudit] },
  { path: '/admin/deals', codes: [PermissionCodes.DealManage] },
  { path: '/admin/audits/vehicle', codes: [PermissionCodes.VehicleAudit] },
  { path: '/admin/audits/driver', codes: [PermissionCodes.DriverAudit] },
  { path: '/admin/audits/driver-certificates', codes: [PermissionCodes.DriverAudit] },
  { path: '/admin/audits/vehicle-certificates', codes: [PermissionCodes.VehicleAudit] },
  { path: '/admin/audits/deal-close', codes: [PermissionCodes.DealManage] },
  { path: '/admin/files', codes: [PermissionCodes.FileManage] },
  { path: '/admin/rbac', codes: [PermissionCodes.RbacManage] },
  { path: '/admin/audit-switches', codes: [PermissionCodes.SystemConfigManage] },
  { path: '/admin/configs', codes: [PermissionCodes.SystemConfigManage] },
  { path: '/admin/audit-logs', codes: [PermissionCodes.AuditLogView] }
]

const hasAnyAdminPermission = computed(() =>
  adminEntries.some((entry) => auth.hasAnyPermission(entry.codes))
)

onMounted(async () => {
  await auth.loadPermissions()
  const target = adminEntries.find((entry) => auth.hasAnyPermission(entry.codes))
  if (target) {
    await router.replace(target.path)
  }
})
</script>
