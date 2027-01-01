<template>
  <div class="page-container">
    <div v-if="canManageConfig" class="page-card" style="margin-bottom: 12px">
      <div class="page-header">
        <h3>审核开关</h3>
        <el-button :loading="loadingSwitches" @click="loadSwitches">刷新</el-button>
      </div>
      <el-alert
        type="info"
        :closable="false"
        style="margin-bottom: 12px"
        title="默认关闭（自动审核通过）：提交后系统自动审核通过；开启后提交进入人工审核。"
      />
      <el-form label-width="150px" @submit.prevent>
        <el-form-item v-for="item in switchDefs" :key="item.key" :label="item.label">
          <el-switch
            :model-value="switchStates[item.key] === true"
            :loading="switchSaving[item.key] === true"
            @change="(val: boolean | string | number) => toggleSwitch(item, val === true)"
          />
          <span class="muted" style="margin-left: 12px">
            {{ switchStates[item.key] === true ? '需人工审核' : '自动审核通过' }}
          </span>
          <span class="muted" style="margin-left: 16px">{{ item.hint }}</span>
        </el-form-item>
      </el-form>
    </div>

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
import { ElMessage } from 'element-plus'
import { useAuthStore } from '@/stores/auth'
import { PermissionCodes } from '@/types/enums'
import type { SystemConfigurationDto } from '@/types/models'
import {
  createSystemConfigApi,
  getSystemConfigsApi,
  updateSystemConfigApi
} from '@/api'
import VehicleAuditPanel from './VehicleAuditPanel.vue'
import DriverAuditPanel from './DriverAuditPanel.vue'
import VehicleCertificateAuditPanel from './VehicleCertificateAuditPanel.vue'
import DriverCertificateAuditPanel from './DriverCertificateAuditPanel.vue'

interface AuditSwitchDef {
  key: string
  label: string
  hint: string
  description: string
}

const switchDefs: AuditSwitchDef[] = [
  {
    key: 'DRIVER_PROFILE_MANUAL_AUDIT_ENABLED',
    label: '司机档案人工审核',
    hint: '司机档案提交审核时生效',
    description: '司机档案人工审核开关：true=提交后需人工审核；false 或未配置=提交后系统自动审核通过（默认）。'
  },
  {
    key: 'DRIVER_CERTIFICATE_MANUAL_AUDIT_ENABLED',
    label: '司机证件人工审核',
    hint: '司机证件提交审核时生效',
    description: '司机证件人工审核开关：true=提交后需人工审核；false 或未配置=提交后系统自动审核通过（默认）。'
  },
  {
    key: 'VEHICLE_PROFILE_MANUAL_AUDIT_ENABLED',
    label: '车辆资料人工审核',
    hint: '车辆资料提交审核时生效',
    description: '车辆资料人工审核开关：true=提交后需人工审核；false 或未配置=提交后系统自动审核通过（默认）。'
  },
  {
    key: 'VEHICLE_CERTIFICATE_MANUAL_AUDIT_ENABLED',
    label: '车辆证件人工审核',
    hint: '车辆证件提交审核时生效',
    description: '车辆证件人工审核开关：true=提交后需人工审核；false 或未配置=提交后系统自动审核通过（默认）。'
  }
]

const auth = useAuthStore()
const activeTab = ref('')

const canVehicleAudit = computed(() => auth.hasPermission(PermissionCodes.VehicleAudit))
const canDriverAudit = computed(() => auth.hasPermission(PermissionCodes.DriverAudit))
const canManageConfig = computed(() => auth.hasPermission(PermissionCodes.SystemConfigManage))
const hasAnyAuditPermission = computed(
  () => canVehicleAudit.value || canDriverAudit.value
)

const loadingSwitches = ref(false)
const switchStates = ref<Record<string, boolean>>({})
const switchSaving = ref<Record<string, boolean>>({})
const switchRows = ref<Record<string, SystemConfigurationDto | undefined>>({})

function isSwitchOn(row: SystemConfigurationDto | undefined): boolean {
  if (!row || !row.isEnabled) {
    return false
  }
  const value = (row.configValue ?? '').trim().toLowerCase()
  return value === 'true' || value === '1'
}

async function loadSwitches(): Promise<void> {
  if (!canManageConfig.value) {
    return
  }
  loadingSwitches.value = true
  try {
    const result = await getSystemConfigsApi({
      keyword: 'MANUAL_AUDIT_ENABLED',
      pageNumber: 1,
      pageSize: 100
    })
    const rows: Record<string, SystemConfigurationDto | undefined> = {}
    const states: Record<string, boolean> = {}
    for (const row of result.items) {
      rows[row.configKey] = row
    }
    for (const item of switchDefs) {
      const row = rows[item.key]
      states[item.key] = isSwitchOn(row)
    }
    switchRows.value = rows
    switchStates.value = states
  } catch {
    switchStates.value = {}
    switchRows.value = {}
  } finally {
    loadingSwitches.value = false
  }
}

async function toggleSwitch(def: AuditSwitchDef, enabled: boolean): Promise<void> {
  if (switchSaving.value[def.key]) {
    return
  }
  const row = switchRows.value[def.key]
  switchSaving.value = { ...switchSaving.value, [def.key]: true }
  try {
    const targetValue = enabled ? 'true' : 'false'
    if (row) {
      await updateSystemConfigApi(row.id, {
        rowVersion: row.rowVersion,
        configValue: targetValue,
        configGroup: row.configGroup || 'AUDIT',
        configDescription: row.configDescription || def.description,
        isEnabled: true
      })
    } else {
      await createSystemConfigApi({
        configKey: def.key,
        configValue: targetValue,
        configGroup: 'AUDIT',
        configDescription: def.description,
        isEnabled: true
      })
    }
    ElMessage.success(`已${enabled ? '开启' : '关闭'}${def.label}`)
    await loadSwitches()
  } catch {
    // 已统一提示。
  } finally {
    const next = { ...switchSaving.value }
    delete next[def.key]
    switchSaving.value = next
  }
}

onMounted(async () => {
  await auth.loadPermissions()
  if (canVehicleAudit.value) {
    activeTab.value = 'vehicle'
  } else if (canDriverAudit.value) {
    activeTab.value = 'driver'
  }
  await loadSwitches()
})
</script>
