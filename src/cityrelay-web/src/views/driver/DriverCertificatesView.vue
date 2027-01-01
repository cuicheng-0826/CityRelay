<template>
  <div class="page-container">
    <div v-if="driversLoaded && drivers.length === 0" class="page-card">
      <el-alert type="info" :closable="false" title="请先建立司机档案后再维护证件。" />
      <div style="margin-top: 12px">
        <el-button type="primary" @click="router.push('/driver')">前往司机档案</el-button>
      </div>
    </div>

    <template v-else>
      <div class="page-card">
        <div class="page-header">
          <h3>司机证件</h3>
          <div class="header-actions">
            <el-select
              v-model="selectedDriverId"
              placeholder="选择所属司机"
              style="width: 260px"
              @change="handleDriverChange"
            >
              <el-option
                v-for="item in drivers"
                :key="item.id"
                :label="driverOptionLabel(item)"
                :value="item.id"
              />
            </el-select>
            <el-button v-if="!isDriverCancelled" type="primary" @click="openCreate">
              新增证件
            </el-button>
          </div>
        </div>

        <el-alert
          v-if="isDriverCancelled"
          type="warning"
          :closable="false"
          title="所选司机档案已注销，不能维护证件。如需继续使用司机证件，请先在司机档案页重新建立司机档案。"
        />
        <div v-if="isDriverCancelled" style="margin: 12px 0">
          <el-button type="primary" @click="router.push('/driver')">前往司机档案</el-button>
        </div>

        <el-table v-loading="loading" :data="certificates" border>
          <el-table-column prop="certificateNo" label="证件编号" width="150" />
          <el-table-column label="证件类型" width="110">
            <template #default="{ row }">
              {{ labelOf(DriverCertificateTypeLabels, row.certificateType) }}
            </template>
          </el-table-column>
          <el-table-column label="状态" width="100">
            <template #default="{ row }">
              <el-tag :type="statusTag(row.certificateStatus)" size="small">
                {{ labelOf(DriverCertificateStatusLabels, row.certificateStatus) }}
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
          <el-table-column label="审核意见" min-width="160">
            <template #default="{ row }">
              {{ row.auditRemark || '-' }}{{ row.auditRemark && row.auditedByUserId === null ? '（系统自动）' : '' }}
            </template>
          </el-table-column>
          <el-table-column label="操作" width="220" fixed="right">
            <template #default="{ row }">
              <el-button v-if="canEdit(row)" link type="primary" @click="openEdit(row)">
                修改
              </el-button>
              <el-button v-if="canEdit(row)" link type="primary" @click="submitAudit(row)">
                提交审核
              </el-button>
              <el-button v-if="row.isCurrent && !isDriverCancelled" link type="primary" @click="openNewVersion(row)">
                换发
              </el-button>
            </template>
          </el-table-column>
        </el-table>
      </div>
    </template>

    <el-dialog v-model="dialogVisible" :title="dialogTitle" width="560px">
      <el-form label-width="100px" @submit.prevent>
        <el-form-item v-if="dialogMode === 'create'" label="所属司机">
          <el-select v-model="form.driverId" placeholder="请选择所属司机" style="width: 100%">
            <el-option
              v-for="item in activeDrivers"
              :key="item.id"
              :label="driverOptionLabel(item)"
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
              v-for="(label, value) in DriverCertificateTypeLabels"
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
        <el-form-item label="正面证件照">
          <FileUploadField
            v-model="form.frontFileId"
            :category="FileCategory.DriverCertificate"
            accept="image/*"
            button-text="上传正面"
          />
        </el-form-item>
        <el-form-item label="背面证件照">
          <FileUploadField
            v-model="form.backFileId"
            :category="FileCategory.DriverCertificate"
            accept="image/*"
            button-text="上传背面"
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
import { useAuthStore } from '@/stores/auth'
import {
  createDriverCertificateApi,
  createDriverCertificateVersionApi,
  getDriverCertificatesApi,
  getMyDriversApi,
  submitDriverCertificateAuditApi,
  updateDriverCertificateApi
} from '@/api'
import FileUploadField from '@/components/FileUploadField.vue'
import type { DriverCertificateDto, DriverDto } from '@/types/models'
import {
  DriverCertificateStatus,
  DriverCertificateStatusLabels,
  DriverCertificateTypeLabels,
  DriverStatus,
  DriverStatusLabels,
  FileCategory,
  labelOf
} from '@/types/enums'

type DialogMode = 'create' | 'edit' | 'newVersion'

const router = useRouter()
const auth = useAuthStore()

const driversLoaded = ref(false)
const drivers = ref<DriverDto[]>([])
const selectedDriverId = ref<number | null>(null)
const loading = ref(false)
const certificates = ref<DriverCertificateDto[]>([])
const dialogVisible = ref(false)
const dialogMode = ref<DialogMode>('create')
const saving = ref(false)
const currentCertificate = ref<DriverCertificateDto | null>(null)

const form = reactive({
  driverId: 0,
  certificateType: 1,
  certificateNumber: '',
  issueDate: null as string | null,
  expiryDate: null as string | null,
  frontFileId: null as number | null,
  backFileId: null as number | null
})

const selectedDriver = computed(
  () => drivers.value.find((item) => item.id === selectedDriverId.value) ?? null
)

// 仅未注销档案可用于新增证件。
const activeDrivers = computed(() =>
  drivers.value.filter((item) => item.driverStatus !== DriverStatus.Cancelled)
)

const isDriverCancelled = computed(
  () => selectedDriver.value?.driverStatus === DriverStatus.Cancelled
)

const dialogTitle = computed(() => {
  if (dialogMode.value === 'edit') return '修改司机证件'
  if (dialogMode.value === 'newVersion') return '换发新证件'
  return '新增司机证件'
})

function driverOptionLabel(driver: DriverDto): string {
  const statusLabel = labelOf(DriverStatusLabels, driver.driverStatus)
  return `${driver.driverNo} ${driver.driverName}（${statusLabel}）`
}

function statusTag(status: number): 'success' | 'warning' | 'info' | 'danger' {
  if (status === DriverCertificateStatus.Approved) return 'success'
  if (status === DriverCertificateStatus.Pending) return 'warning'
  if (status === DriverCertificateStatus.Rejected) return 'danger'
  return 'info'
}

function canEdit(row: DriverCertificateDto): boolean {
  return (
    !isDriverCancelled.value &&
    row.isCurrent &&
    (row.certificateStatus === DriverCertificateStatus.NotSubmitted ||
      row.certificateStatus === DriverCertificateStatus.Rejected)
  )
}

onMounted(async () => {
  await auth.loadDriver(true).catch(() => undefined)
  await loadDrivers()
  if (selectedDriverId.value !== null) {
    await loadCertificates()
  }
})

async function loadDrivers(): Promise<void> {
  try {
    drivers.value = await getMyDriversApi()
  } catch {
    drivers.value = auth.driver ? [auth.driver] : []
  }
  if (drivers.value.length === 0) {
    selectedDriverId.value = null
  } else {
    // 默认选中最新未注销档案；全部已注销时选中最新档案只读查看。
    const active = drivers.value.find(
      (item) => item.driverStatus !== DriverStatus.Cancelled
    )
    selectedDriverId.value = active ? active.id : drivers.value[0].id
  }
  driversLoaded.value = true
}

async function handleDriverChange(): Promise<void> {
  dialogVisible.value = false
  await loadCertificates()
}

async function loadCertificates(): Promise<void> {
  const driverId = selectedDriverId.value
  if (driverId === null) {
    certificates.value = []
    return
  }
  loading.value = true
  try {
    const result = await getDriverCertificatesApi(driverId)
    certificates.value = result.items
  } catch {
    certificates.value = []
  } finally {
    loading.value = false
  }
}

function resetForm(): void {
  form.driverId = 0
  form.certificateType = 1
  form.certificateNumber = ''
  form.issueDate = null
  form.expiryDate = null
  form.frontFileId = null
  form.backFileId = null
}

function openCreate(): void {
  dialogMode.value = 'create'
  currentCertificate.value = null
  resetForm()
  // 默认关联当前正在查看的未注销档案；否则取最新未注销档案。
  if (selectedDriver.value && selectedDriver.value.driverStatus !== DriverStatus.Cancelled) {
    form.driverId = selectedDriver.value.id
  } else {
    form.driverId = activeDrivers.value[0]?.id ?? 0
  }
  dialogVisible.value = true
}

function openEdit(row: DriverCertificateDto): void {
  dialogMode.value = 'edit'
  currentCertificate.value = row
  form.certificateType = row.certificateType
  form.certificateNumber = ''
  form.issueDate = row.issueDate
  form.expiryDate = row.expiryDate
  form.frontFileId = row.frontFileId
  form.backFileId = row.backFileId
  dialogVisible.value = true
}

function openNewVersion(row: DriverCertificateDto): void {
  dialogMode.value = 'newVersion'
  currentCertificate.value = row
  resetForm()
  form.certificateType = row.certificateType
  dialogVisible.value = true
}

async function save(): Promise<void> {
  if (dialogMode.value === 'create' && !form.driverId) {
    ElMessage.warning('请选择所属司机')
    return
  }
  const basePayload = {
    certificateType: form.certificateType,
    certificateNumber: form.certificateNumber.trim() || null,
    frontFileId: form.frontFileId,
    backFileId: form.backFileId,
    issueDate: form.issueDate || null,
    expiryDate: form.expiryDate || null
  }

  saving.value = true
  try {
    if (dialogMode.value === 'create') {
      await createDriverCertificateApi(form.driverId, basePayload)
      // 创建后切换到所选司机档案，便于核对新增证件。
      selectedDriverId.value = form.driverId
      ElMessage.success('证件已新增')
    } else if (dialogMode.value === 'edit' && currentCertificate.value) {
      await updateDriverCertificateApi(currentCertificate.value.id, {
        certificateNumber: basePayload.certificateNumber,
        frontFileId: basePayload.frontFileId,
        backFileId: basePayload.backFileId,
        issueDate: basePayload.issueDate,
        expiryDate: basePayload.expiryDate,
        rowVersion: currentCertificate.value.rowVersion
      })
      ElMessage.success('证件已修改')
    } else if (dialogMode.value === 'newVersion' && currentCertificate.value) {
      await createDriverCertificateVersionApi(currentCertificate.value.id, basePayload)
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

async function submitAudit(row: DriverCertificateDto): Promise<void> {
  try {
    await ElMessageBox.confirm('确认提交该证件审核吗？', '提交审核', { type: 'info' })
  } catch {
    return
  }
  try {
    await submitDriverCertificateAuditApi(row.id, row.rowVersion)
    await loadCertificates()
    const updated = certificates.value.find((item) => item.id === row.id)
    if (
      updated &&
      updated.certificateStatus === DriverCertificateStatus.Approved &&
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
