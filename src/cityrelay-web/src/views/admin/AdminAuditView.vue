<template>
  <div class="page-container">
    <div class="page-card">
      <el-alert
        v-if="auth.permissionsLoaded && !hasAnyAuditPermission"
        type="warning"
        :closable="false"
        title="当前账号没有审核管理权限。"
      />
      <div v-else-if="!auth.permissionsLoaded" class="empty-tip">正在加载权限…</div>
      <el-tabs v-else v-model="activeTab">
        <el-tab-pane v-if="canVehicleAudit" label="车辆审核" name="vehicle">
          <VehicleAuditPanel v-if="activeTab === 'vehicle'" />
        </el-tab-pane>
        <el-tab-pane v-if="canDriverAudit" label="司机审核" name="driver">
          <DriverAuditPanel v-if="activeTab === 'driver'" />
        </el-tab-pane>
        <el-tab-pane v-if="canDriverAudit" label="司机证件审核" name="driverCertificate">
          <DriverCertificateAuditPanel v-if="activeTab === 'driverCertificate'" />
        </el-tab-pane>
        <el-tab-pane v-if="canVehicleAudit" label="车辆证件审核" name="vehicleCertificate">
          <VehicleCertificateAuditPanel v-if="activeTab === 'vehicleCertificate'" />
        </el-tab-pane>
      </el-tabs>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useAuthStore } from '@/stores/auth'
import { PermissionCodes } from '@/types/enums'
import VehicleAuditPanel from './VehicleAuditPanel.vue'
import DriverAuditPanel from './DriverAuditPanel.vue'
import VehicleCertificateAuditPanel from './VehicleCertificateAuditPanel.vue'
import DriverCertificateAuditPanel from './DriverCertificateAuditPanel.vue'

const auth = useAuthStore()
const activeTab = ref('')

const canVehicleAudit = computed(() => auth.hasPermission(PermissionCodes.VehicleAudit))
const canDriverAudit = computed(() => auth.hasPermission(PermissionCodes.DriverAudit))
const hasAnyAuditPermission = computed(
  () => canVehicleAudit.value || canDriverAudit.value
)

onMounted(async () => {
  await auth.loadPermissions()
  if (canVehicleAudit.value) {
    activeTab.value = 'vehicle'
  } else if (canDriverAudit.value) {
    activeTab.value = 'driver'
  }
})
</script>
