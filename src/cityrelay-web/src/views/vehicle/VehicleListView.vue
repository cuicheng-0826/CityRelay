<template>
  <div class="page-container">
    <div class="page-card">
      <div class="page-header">
        <h3>我的车辆</h3>
        <el-button type="primary" @click="openCreate">新增车辆</el-button>
      </div>

      <el-table v-loading="loading" :data="vehicles" border>
        <el-table-column prop="vehicleNo" label="车辆编号" width="150" />
        <el-table-column prop="plateNumber" label="车牌号" width="120" />
        <el-table-column label="车型" width="100">
          <template #default="{ row }">{{ labelOf(VehicleTypeLabels, row.vehicleType) }}</template>
        </el-table-column>
        <el-table-column label="车长(米)" width="100">
          <template #default="{ row }">{{ row.vehicleLength ?? '-' }}</template>
        </el-table-column>
        <el-table-column label="载重(吨)" width="100">
          <template #default="{ row }">{{ row.loadWeight ?? '-' }}</template>
        </el-table-column>
        <el-table-column label="状态" width="90">
          <template #default="{ row }">
            <el-tag :type="statusTag(row.vehicleStatus)" size="small">
              {{ labelOf(VehicleStatusLabels, row.vehicleStatus) }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="审核状态" width="100">
          <template #default="{ row }">
            <el-tag :type="auditTag(row.auditStatus)" size="small">
              {{ labelOf(VehicleAuditStatusLabels, row.auditStatus) }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="操作" width="260" fixed="right">
          <template #default="{ row }">
            <el-button link type="primary" @click="router.push(`/vehicles/${row.id}`)">
              详情
            </el-button>
            <el-button
              v-if="row.vehicleStatus === VehicleStatus.Disabled"
              link
              type="primary"
              @click="changeStatus(row, VehicleStatus.Normal, '恢复正常')"
            >
              恢复正常
            </el-button>
            <el-button
              v-if="row.vehicleStatus === VehicleStatus.Normal"
              link
              type="warning"
              @click="changeStatus(row, VehicleStatus.Disabled, '禁用')"
            >
              禁用
            </el-button>
            <el-button
              v-if="row.vehicleStatus !== VehicleStatus.Cancelled"
              link
              type="danger"
              @click="changeStatus(row, VehicleStatus.Cancelled, '注销')"
            >
              注销
            </el-button>
          </template>
        </el-table-column>
      </el-table>

      <div class="pagination-bar">
        <el-pagination
          v-model:current-page="pageNumber"
          v-model:page-size="pageSize"
          :total="total"
          :page-sizes="[10, 20, 50]"
          layout="total, sizes, prev, pager, next"
          @current-change="load"
          @size-change="onSizeChange"
        />
      </div>
    </div>

    <el-dialog v-model="dialogVisible" title="新增车辆" width="480px">
      <el-form :model="form" label-width="90px" @submit.prevent>
        <el-form-item label="车牌号" required>
          <el-input v-model="form.plateNumber" placeholder="如 沪A12345" clearable />
        </el-form-item>
        <el-form-item label="车型" required>
          <el-select v-model="form.vehicleType" style="width: 100%">
            <el-option
              v-for="(label, value) in VehicleTypeLabels"
              :key="value"
              :label="label"
              :value="Number(value)"
            />
          </el-select>
        </el-form-item>
        <el-form-item label="车长(米)">
          <el-input-number
            v-model="form.vehicleLength"
            :min="0"
            :precision="2"
            :step="0.1"
            style="width: 100%"
          />
        </el-form-item>
        <el-form-item label="载重(吨)">
          <el-input-number
            v-model="form.loadWeight"
            :min="0"
            :precision="2"
            :step="0.1"
            style="width: 100%"
          />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="dialogVisible = false">取消</el-button>
        <el-button type="primary" :loading="saving" @click="createVehicle">保存</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import { ElMessage, ElMessageBox } from 'element-plus'
import {
  changeVehicleStatusApi,
  createVehicleApi,
  getVehiclePageApi
} from '@/api'
import type { VehicleDto } from '@/types/models'
import {
  VehicleAuditStatus,
  VehicleAuditStatusLabels,
  VehicleStatus,
  VehicleStatusLabels,
  VehicleTypeLabels,
  labelOf
} from '@/types/enums'

const router = useRouter()

const loading = ref(false)
const vehicles = ref<VehicleDto[]>([])
const pageNumber = ref(1)
const pageSize = ref(20)
const total = ref(0)

const dialogVisible = ref(false)
const saving = ref(false)
const form = reactive({
  plateNumber: '',
  vehicleType: 1,
  vehicleLength: null as number | null,
  loadWeight: null as number | null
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

onMounted(load)

async function load(): Promise<void> {
  loading.value = true
  try {
    const result = await getVehiclePageApi(pageNumber.value, pageSize.value)
    vehicles.value = result.items
    total.value = result.totalCount
  } catch {
    vehicles.value = []
  } finally {
    loading.value = false
  }
}

function onSizeChange(): void {
  pageNumber.value = 1
  void load()
}

function openCreate(): void {
  form.plateNumber = ''
  form.vehicleType = 1
  form.vehicleLength = null
  form.loadWeight = null
  dialogVisible.value = true
}

async function createVehicle(): Promise<void> {
  if (!form.plateNumber.trim()) {
    ElMessage.warning('请输入车牌号')
    return
  }
  saving.value = true
  try {
    await createVehicleApi({
      plateNumber: form.plateNumber.trim(),
      vehicleType: form.vehicleType,
      vehicleLength: form.vehicleLength,
      loadWeight: form.loadWeight
    })
    dialogVisible.value = false
    ElMessage.success('车辆已新增')
    pageNumber.value = 1
    await load()
  } catch {
    // 已统一提示。
  } finally {
    saving.value = false
  }
}

async function changeStatus(vehicle: VehicleDto, targetStatus: number, label: string): Promise<void> {
  try {
    await ElMessageBox.confirm(`确认${label}车辆「${vehicle.plateNumber}」吗？`, `车辆${label}`, {
      type: 'warning'
    })
  } catch {
    return
  }
  try {
    await changeVehicleStatusApi(vehicle.id, targetStatus, vehicle.rowVersion)
    ElMessage.success(`已${label}`)
    await load()
  } catch {
    // 已统一提示。
  }
}
</script>
