<template>
  <div class="page-container">
    <div v-if="vehiclesLoaded && vehicles.length === 0" class="page-card">
      <el-alert type="info" :closable="false" title="请先创建车辆后再维护车辆证件。" />
      <div style="margin-top: 12px">
        <el-button type="primary" @click="router.push('/vehicles')">前往我的车辆</el-button>
      </div>
    </div>

    <template v-else>
      <div class="page-card">
        <div class="page-header">
          <h3>车辆证件</h3>
          <div class="header-actions">
            <el-select
              v-model="selectedVehicleId"
              placeholder="选择所属车辆"
              style="width: 260px"
              @change="handleVehicleChange"
            >
              <el-option
                v-for="item in vehicles"
                :key="item.id"
                :label="vehicleOptionLabel(item)"
                :value="item.id"
              />
            </el-select>
            <el-button v-if="canMaintain" type="primary" @click="openCreate">
              新增证件
            </el-button>
          </div>
        </div>

        <el-alert
          v-if="isVehicleDisabled"
          type="warning"
          :closable="false"
          title="所选车辆已禁用，不能维护证件。如需继续使用车辆证件，请先在车辆详情页恢复正常。"
        />
        <div v-if="isVehicleDisabled" style="margin: 12px 0">
          <el-button type="primary" @click="router.push(`/vehicles/${selectedVehicleId}`)">
            前往车辆详情
          </el-button>
        </div>
        <el-alert
          v-if="isVehicleCancelled"
          type="warning"
          :closable="false"
          title="所选车辆已注销，不能维护证件。如需继续使用车辆证件，请先重新创建车辆。"
        />

        <el-table v-loading="loading" :data="certificates" border>
          <el-table-column prop="certificateNo" label="证件编号" width="150" />
          <el-table-column label="证件类型" width="130">
            <template #default="{ row }">
              {{ labelOf(VehicleCertificateTypeLabels, row.certificateType) }}
            </template>
          </el-table-column>
          <el-table-column label="状态" width="100">
            <template #default="{ row }">
              <el-tag :type="statusTag(row.certificateStatus)" size="small">
                {{ labelOf(VehicleCertificateStatusLabels, row.certificateStatus) }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column label="版本" width="80">
            <template #default="{ row }">
              <el-tag v-if="row.isCurrent" type="success" size="small">当前</el-tag>
              <span v-else class="muted">历史</span>
            </template>
          </el-table-column>
          <el-table-column label="签发日期" width="120">
            <template #default="{ row }">{{ row.issueDate || '-' }}</template>
          </el-table-column>
          <el-table-column label="到期日期" width="120">
            <template #default="{ row }">{{ row.expiryDate || '-' }}</template>
          </el-table-column>
          <el-table-column label="证件号码" width="100">
            <template #default="{ row }">
              {{ row.hasCertificateNumber ? '已设置' : '未设置' }}
            </template>
          </el-table-column>
          <el-table-column label="证件照" width="100">
            <template #default="{ row }">
              {{ row.fileId ? '已上传' : '未上传' }}
            </template>
          </el-table-column>
          <el-table-column label="审核意见" min-width="160">
            <template #default="{ row }">{{ row.auditRemark || '-' }}</template>
          </el-table-column>
          <el-table-column label="操作" width="220" fixed="right">
            <template #default="{ row }">
              <el-button v-if="canEdit(row)" link type="primary" @click="openEdit(row)">
                修改
              </el-button>
              <el-button v-if="canEdit(row)" link type="primary" @click="submitAudit(row)">
                提交审核
              </el-button>
              <el-button v-if="canRenew(row)" link type="primary" @click="openNewVersion(row)">
                换发
              </el-button>
            </template>
          </el-table-column>
        </el-table>
      </div>
    </template>

    <el-dialog v-model="dialogVisible" :title="dialogTitle" width="560px">
      <el-form label-width="100px" @submit.prevent>
        <el-form-item v-if="dialogMode === 'create'" label="所属车辆">
          <el-select v-model="form.vehicleId" placeholder="请选择所属车辆" style="width: 100%">
            <el-option
              v-for="item in activeVehicles"
              :key="item.id"
              :label="vehicleOptionLabel(item)"
              :value="item.id"
            />
          </el-select>
        </el-form-item>
        <el-form-item v-if="dialogMode !== 'newVersion'" label="证件类型">
          <el-select
            v-model="form.certificateType"
            :disabled="dialogMode === 'edit'"
            style="width: 100%"
          >
            <el-option
              v-for="(label, value) in VehicleCertificateTypeLabels"
              :key="value"
              :label="label"
              :value="Number(value)"
            />
          </el-select>
        </el-form-item>
        <el-form-item label="证件号码">
          <el-input
            v-model="form.certificateNumber"
            placeholder="选填，服务端加密保存"
            clearable
          />
        </el-form-item>
        <el-form-item label="签发日期">
          <el-date-picker
            v-model="form.issueDate"
            type="date"
            value-format="YYYY-MM-DD"
            placeholder="选填"
            style="width: 100%"
          />
        </el-form-item>
        <el-form-item label="到期日期">
          <el-date-picker
            v-model="form.expiryDate"
            type="date"
            value-format="YYYY-MM-DD"
            placeholder="选填"
            style="width: 100%"
          />
        </el-form-item>
        <el-form-item label="证件照">
          <FileUploadField
            v-model="form.fileId"
            :category="FileCategory.VehicleCertificate"
            accept="image/*"
            button-text="上传证件照"
          />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="dialogVisible = false">取消</el-button>
        <el-button type="primary" :loading="saving" @click="save">保存</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import { ElMessage, ElMessageBox } from 'element-plus'
import {
  createVehicleCertificateApi,
  createVehicleCertificateVersionApi,
  getVehicleCertificatesApi,
  getVehiclePageApi,
  submitVehicleCertificateAuditApi,
  updateVehicleCertificateApi
} from '@/api'
import FileUploadField from '@/components/FileUploadField.vue'
import type { VehicleCertificateDto, VehicleDto } from '@/types/models'
import {
  FileCategory,
  labelOf,
  VehicleCertificateStatus,
  VehicleCertificateStatusLabels,
  VehicleCertificateTypeLabels,
  VehicleStatus,
  VehicleStatusLabels
} from '@/types/enums'

type DialogMode = 'create' | 'edit' | 'newVersion'

const router = useRouter()

const vehiclesLoaded = ref(false)
const vehicles = ref<VehicleDto[]>([])
const selectedVehicleId = ref<number | null>(null)
const loading = ref(false)
const certificates = ref<VehicleCertificateDto[]>([])
const dialogVisible = ref(false)
const dialogMode = ref<DialogMode>('create')
const saving = ref(false)
const currentCertificate = ref<VehicleCertificateDto | null>(null)

const form = reactive({
  vehicleId: 0,
  certificateType: 2,
  certificateNumber: '',
  issueDate: null as string | null,
  expiryDate: null as string | null,
  fileId: null as number | null
})

const selectedVehicle = computed(
  () => vehicles.value.find((item) => item.id === selectedVehicleId.value) ?? null
)

// 仅正常状态车辆可用于新增证件。
const activeVehicles = computed(() =>
  vehicles.value.filter((item) => item.vehicleStatus === VehicleStatus.Normal)
)

const isVehicleDisabled = computed(
  () => selectedVehicle.value?.vehicleStatus === VehicleStatus.Disabled
)

const isVehicleCancelled = computed(
  () => selectedVehicle.value?.vehicleStatus === VehicleStatus.Cancelled
)

// 车辆非正常状态（禁用/注销）时后端拒绝维护证件，前端同步收敛操作入口。
const canMaintain = computed(
  () => selectedVehicle.value?.vehicleStatus === VehicleStatus.Normal
)

const dialogTitle = computed(() => {
  if (dialogMode.value === 'edit') return '修改车辆证件'
  if (dialogMode.value === 'newVersion') return '换发新证件'
  return '新增车辆证件'
})

function vehicleOptionLabel(vehicle: VehicleDto): string {
  const statusLabel = labelOf(VehicleStatusLabels, vehicle.vehicleStatus)
  return `${vehicle.vehicleNo} ${vehicle.plateNumber}（${statusLabel}）`
}

function statusTag(status: number): 'success' | 'warning' | 'info' | 'danger' {
  if (status === VehicleCertificateStatus.Approved) return 'success'
  if (status === VehicleCertificateStatus.Pending) return 'warning'
  if (status === VehicleCertificateStatus.Rejected) return 'danger'
  return 'info'
}

function canEdit(row: VehicleCertificateDto): boolean {
  return (
    canMaintain.value &&
    row.isCurrent &&
    (row.certificateStatus === VehicleCertificateStatus.NotSubmitted ||
      row.certificateStatus === VehicleCertificateStatus.Rejected)
  )
}

function canRenew(row: VehicleCertificateDto): boolean {
  return canMaintain.value && row.isCurrent
}

onMounted(async () => {
  await loadVehicles()
  if (selectedVehicleId.value !== null) {
    await loadCertificates()
  }
})

async function loadVehicles(): Promise<void> {
  try {
    const result = await getVehiclePageApi(1, 100)
    vehicles.value = result.items
  } catch {
    vehicles.value = []
  }
  if (vehicles.value.length === 0) {
    selectedVehicleId.value = null
  } else {
    // 默认选中最新正常车辆；全部禁用/注销时选中第一辆只读查看。
    const active = vehicles.value.find((item) => item.vehicleStatus === VehicleStatus.Normal)
    selectedVehicleId.value = active ? active.id : vehicles.value[0].id
  }
  vehiclesLoaded.value = true
}

async function handleVehicleChange(): Promise<void> {
  dialogVisible.value = false
  await loadCertificates()
}

async function loadCertificates(): Promise<void> {
  const vehicleId = selectedVehicleId.value
  if (vehicleId === null) {
    certificates.value = []
    return
  }
  loading.value = true
  try {
    const result = await getVehicleCertificatesApi(vehicleId)
    certificates.value = result.items
  } catch {
    certificates.value = []
  } finally {
    loading.value = false
  }
}

function resetForm(): void {
  form.vehicleId = 0
  form.certificateType = 2
  form.certificateNumber = ''
  form.issueDate = null
  form.expiryDate = null
  form.fileId = null
}

function openCreate(): void {
  dialogMode.value = 'create'
  currentCertificate.value = null
  resetForm()
  // 默认关联当前正在查看的正常车辆；否则取最新正常车辆。
  if (selectedVehicle.value && selectedVehicle.value.vehicleStatus === VehicleStatus.Normal) {
    form.vehicleId = selectedVehicle.value.id
  } else {
    form.vehicleId = activeVehicles.value[0]?.id ?? 0
  }
  dialogVisible.value = true
}

function openEdit(row: VehicleCertificateDto): void {
  dialogMode.value = 'edit'
  currentCertificate.value = row
  form.certificateType = row.certificateType
  form.certificateNumber = ''
  form.issueDate = row.issueDate
  form.expiryDate = row.expiryDate
  form.fileId = row.fileId
  dialogVisible.value = true
}

function openNewVersion(row: VehicleCertificateDto): void {
  dialogMode.value = 'newVersion'
  currentCertificate.value = row
  resetForm()
  form.certificateType = row.certificateType
  dialogVisible.value = true
}

async function save(): Promise<void> {
  if (dialogMode.value === 'create' && !form.vehicleId) {
    ElMessage.warning('请选择所属车辆')
    return
  }
  const basePayload = {
    certificateType: form.certificateType,
    certificateNumber: form.certificateNumber.trim() || null,
    fileId: form.fileId,
    issueDate: form.issueDate || null,
    expiryDate: form.expiryDate || null
  }

  saving.value = true
  try {
    if (dialogMode.value === 'create') {
      await createVehicleCertificateApi(form.vehicleId, basePayload)
      // 创建后切换到所选车辆，便于核对新增证件。
      selectedVehicleId.value = form.vehicleId
      ElMessage.success('证件已新增')
    } else if (dialogMode.value === 'edit' && currentCertificate.value) {
      await updateVehicleCertificateApi(currentCertificate.value.id, {
        certificateNumber: basePayload.certificateNumber,
        fileId: basePayload.fileId,
        issueDate: basePayload.issueDate,
        expiryDate: basePayload.expiryDate,
        rowVersion: currentCertificate.value.rowVersion
      })
      ElMessage.success('证件已修改')
    } else if (dialogMode.value === 'newVersion' && currentCertificate.value) {
      await createVehicleCertificateVersionApi(currentCertificate.value.id, basePayload)
      ElMessage.success('已换发新版本')
    }
    dialogVisible.value = false
    await loadCertificates()
  } catch {
    // 已统一提示。
  } finally {
    saving.value = false
  }
}

async function submitAudit(row: VehicleCertificateDto): Promise<void> {
  try {
    await ElMessageBox.confirm('确认提交该证件审核吗？', '提交审核', { type: 'info' })
  } catch {
    return
  }
  try {
    await submitVehicleCertificateAuditApi(row.id, row.rowVersion)
    await loadCertificates()
    const updated = certificates.value.find((item) => item.id === row.id)
    if (
      updated &&
      updated.certificateStatus === VehicleCertificateStatus.Approved &&
      updated.auditedByUserId === null
    ) {
      ElMessage.success('已提交，证件已自动审核通过')
    } else {
      ElMessage.success('已提交审核')
    }
  } catch {
    // 已统一提示。
  }
}
</script>

<style scoped>
.header-actions {
  display: flex;
  align-items: center;
  gap: 12px;
}
</style>
