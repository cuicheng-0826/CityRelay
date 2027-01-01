<template>
  <div class="page-container">
    <div v-if="loading" class="page-card empty-tip">加载中…</div>

    <template v-else-if="vehicle">
      <div class="page-card">
        <div class="page-header">
          <h3>车辆详情</h3>
          <el-space>
            <el-button @click="router.push('/vehicles')">返回列表</el-button>
            <el-button @click="openEdit">修改资料</el-button>
            <el-button v-if="canSubmitAudit" type="primary" :loading="submittingAudit" @click="submitAudit">
              提交审核
            </el-button>
            <el-button
              v-if="vehicle.vehicleStatus === VehicleStatus.Disabled"
              :loading="changingStatus"
              @click="changeStatus(VehicleStatus.Normal, '恢复正常')"
            >
              恢复正常
            </el-button>
            <el-button
              v-if="vehicle.vehicleStatus === VehicleStatus.Normal"
              type="warning"
              :loading="changingStatus"
              @click="changeStatus(VehicleStatus.Disabled, '禁用')"
            >
              禁用
            </el-button>
            <el-button
              v-if="vehicle.vehicleStatus !== VehicleStatus.Cancelled"
              type="danger"
              :loading="changingStatus"
              @click="changeStatus(VehicleStatus.Cancelled, '注销')"
            >
              注销
            </el-button>
          </el-space>
        </div>

        <el-descriptions :column="2" border>
          <el-descriptions-item label="车辆编号">{{ vehicle.vehicleNo }}</el-descriptions-item>
          <el-descriptions-item label="车牌号">{{ vehicle.plateNumber }}</el-descriptions-item>
          <el-descriptions-item label="车型">
            {{ labelOf(VehicleTypeLabels, vehicle.vehicleType) }}
          </el-descriptions-item>
          <el-descriptions-item label="车长(米)">
            {{ vehicle.vehicleLength ?? '-' }}
          </el-descriptions-item>
          <el-descriptions-item label="载重(吨)">
            {{ vehicle.loadWeight ?? '-' }}
          </el-descriptions-item>
          <el-descriptions-item label="车辆状态">
            <el-tag :type="statusTag(vehicle.vehicleStatus)" size="small">
              {{ labelOf(VehicleStatusLabels, vehicle.vehicleStatus) }}
            </el-tag>
          </el-descriptions-item>
          <el-descriptions-item label="审核状态">
            <el-tag :type="auditTag(vehicle.auditStatus)" size="small">
              {{ labelOf(VehicleAuditStatusLabels, vehicle.auditStatus) }}
            </el-tag>
          </el-descriptions-item>
          <el-descriptions-item label="最近审核意见">
            {{ vehicle.lastAuditRemark || '-' }}
          </el-descriptions-item>
          <el-descriptions-item label="创建时间">
            {{ formatDateTime(vehicle.createdAt) }}
          </el-descriptions-item>
          <el-descriptions-item label="更新时间">
            {{ formatDateTime(vehicle.updatedAt) }}
          </el-descriptions-item>
        </el-descriptions>
      </div>

      <div class="page-card">
        <h3>审核历史</h3>
        <el-table v-loading="loadingHistory" :data="history" border>
          <el-table-column label="动作" width="110">
            <template #default="{ row }">{{ labelOf(AuditActionTypeLabels, row.auditAction) }}</template>
          </el-table-column>
          <el-table-column label="状态变化" width="180">
            <template #default="{ row }">
              {{ row.previousAuditStatus === null ? '-' : labelOf(VehicleAuditStatusLabels, row.previousAuditStatus) }}
              →
              {{ labelOf(VehicleAuditStatusLabels, row.currentAuditStatus) }}
            </template>
          </el-table-column>
          <el-table-column label="审核意见" min-width="200">
            <template #default="{ row }">{{ row.auditRemark || '-' }}</template>
          </el-table-column>
          <el-table-column label="操作人类型" width="140">
            <template #default="{ row }">{{ labelOf(AuditOperatorTypeLabels, row.operatorType) }}</template>
          </el-table-column>
          <el-table-column label="时间" width="180">
            <template #default="{ row }">{{ formatDateTime(row.createdAt) }}</template>
          </el-table-column>
        </el-table>
      </div>
    </template>

    <div v-else class="page-card empty-tip">车辆不存在或无权查看。</div>

    <el-dialog v-model="editVisible" title="修改车辆资料" width="480px">
      <el-form :model="editForm" label-width="90px" @submit.prevent>
        <el-form-item label="车牌号" required>
          <el-input v-model="editForm.plateNumber" clearable />
        </el-form-item>
        <el-form-item label="车型" required>
          <el-select v-model="editForm.vehicleType" style="width: 100%">
            <el-option
              v-for="(label, value) in VehicleTypeLabels"
              :key="value"
              :label="label"
              :value="Number(value)"
            />
          </el-select>
        </el-form-item>
        <el-form-item label="车长(米)">
          <el-input-number v-model="editForm.vehicleLength" :min="0" :precision="2" :step="0.1" style="width: 100%" />
        </el-form-item>
        <el-form-item label="载重(吨)">
          <el-input-number v-model="editForm.loadWeight" :min="0" :precision="2" :step="0.1" style="width: 100%" />
        </el-form-item>
      </el-form>
      <el-alert type="info" :closable="false" title="修改资料后审核状态将重置为未提交，需要重新提交审核。" />
      <template #footer>
        <el-button @click="editVisible = false">取消</el-button>
        <el-button type="primary" :loading="savingEdit" @click="saveEdit">保存</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ElMessage, ElMessageBox } from 'element-plus'
import {
  changeVehicleStatusApi,
  getVehicleApi,
  getVehicleAuditHistoryApi,
  submitVehicleAuditApi,
  updateVehicleApi
} from '@/api'
import type { VehicleAuditRecordDto, VehicleDto } from '@/types/models'
import {
  AuditActionTypeLabels,
  AuditOperatorTypeLabels,
  VehicleAuditStatus,
  VehicleAuditStatusLabels,
  VehicleStatus,
  VehicleStatusLabels,
  VehicleTypeLabels,
  labelOf
} from '@/types/enums'
import { formatDateTime } from '@/utils/format'

const route = useRoute()
const router = useRouter()

const loading = ref(true)
const vehicle = ref<VehicleDto | null>(null)
const history = ref<VehicleAuditRecordDto[]>([])
const loadingHistory = ref(false)

const editVisible = ref(false)
const savingEdit = ref(false)
const submittingAudit = ref(false)
const changingStatus = ref(false)

const editForm = reactive({
  plateNumber: '',
  vehicleType: 1,
  vehicleLength: null as number | null,
  loadWeight: null as number | null
})

const vehicleId = computed(() => Number(route.params.vehicleId))

const canSubmitAudit = computed(() => {
  const current = vehicle.value
  if (!current) {
    return false
  }
  return (
    current.vehicleStatus !== VehicleStatus.Cancelled &&
    (current.auditStatus === VehicleAuditStatus.NotSubmitted ||
      current.auditStatus === VehicleAuditStatus.Rejected)
  )
})

function statusTag(status: number): 'success' | 'warning' | 'info' {
  if (status === VehicleStatus.Normal) return 'success'
  if (status === VehicleStatus.Disabled) return 'warning'
  return 'info'
}

function auditTag(status: number): 'success' | 'warning' | 'info' | 'danger' {
  if (status === VehicleAuditStatus.Approved) return 'success'
  if (status === VehicleAuditStatus.Pending) return 'warning'
  if (status === VehicleAuditStatus.Rejected) return 'danger'
  return 'info'
}

onMounted(async () => {
  await loadVehicle()
  await loadHistory()
})

async function loadVehicle(): Promise<void> {
  loading.value = true
  try {
    vehicle.value = await getVehicleApi(vehicleId.value)
  } catch {
    vehicle.value = null
  } finally {
    loading.value = false
  }
}

async function loadHistory(): Promise<void> {
  loadingHistory.value = true
  try {
    const result = await getVehicleAuditHistoryApi(vehicleId.value)
    history.value = result.items
  } catch {
    history.value = []
  } finally {
    loadingHistory.value = false
  }
}

function openEdit(): void {
  const current = vehicle.value
  if (!current) {
    return
  }
  editForm.plateNumber = current.plateNumber
  editForm.vehicleType = current.vehicleType
  editForm.vehicleLength = current.vehicleLength
  editForm.loadWeight = current.loadWeight
  editVisible.value = true
}

async function saveEdit(): Promise<void> {
  const current = vehicle.value
  if (!current) {
    return
  }
  if (!editForm.plateNumber.trim()) {
    ElMessage.warning('请输入车牌号')
    return
  }
  savingEdit.value = true
  try {
    await updateVehicleApi(current.id, {
      plateNumber: editForm.plateNumber.trim(),
      vehicleType: editForm.vehicleType,
      vehicleLength: editForm.vehicleLength,
      loadWeight: editForm.loadWeight,
      rowVersion: current.rowVersion
    })
    editVisible.value = false
    ElMessage.success('车辆资料已更新')
    await loadVehicle()
  } catch {
    // 已统一提示。
  } finally {
    savingEdit.value = false
  }
}

async function submitAudit(): Promise<void> {
  const current = vehicle.value
  if (!current) {
    return
  }
  try {
    await ElMessageBox.confirm('确认提交车辆资料审核吗？', '提交审核', { type: 'info' })
  } catch {
    return
  }
  submittingAudit.value = true
  try {
    await submitVehicleAuditApi(current.id, current.rowVersion)
    await loadVehicle()
    await loadHistory()
    if (vehicle.value?.auditStatus === VehicleAuditStatus.Approved) {
      ElMessage.success('已提交，车辆已自动审核通过')
    } else {
      ElMessage.success('已提交审核')
    }
  } catch {
    // 已统一提示。
  } finally {
    submittingAudit.value = false
  }
}

async function changeStatus(targetStatus: number, label: string): Promise<void> {
  const current = vehicle.value
  if (!current) {
    return
  }
  try {
    await ElMessageBox.confirm(`确认${label}车辆「${current.plateNumber}」吗？`, `车辆${label}`, {
      type: 'warning'
    })
  } catch {
    return
  }
  changingStatus.value = true
  try {
    await changeVehicleStatusApi(current.id, targetStatus, current.rowVersion)
    ElMessage.success(`已${label}`)
    await loadVehicle()
  } catch {
    // 已统一提示。
  } finally {
    changingStatus.value = false
  }
}
</script>
