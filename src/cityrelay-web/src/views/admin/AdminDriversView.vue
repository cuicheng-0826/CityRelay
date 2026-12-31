<template>
  <div class="page-container admin-page">
    <div class="page-card">
      <el-alert
        v-if="auth.permissionsLoaded && !allowed"
        type="warning"
        :closable="false"
        title="当前账号没有后台司机列表与状态管理权限（需要 DRIVER_AUDIT）。"
      />
      <div v-else-if="!auth.permissionsLoaded" class="empty-tip">正在加载权限…</div>
      <template v-else>
        <div class="page-header">
          <h3>全部司机</h3>
          <el-button :loading="loading" @click="load">刷新</el-button>
        </div>

        <el-form :inline="true" @submit.prevent>
          <el-form-item label="关键字">
            <el-input
              v-model="filters.keyword"
              placeholder="司机编号 / 姓名 / 所属用户编号或昵称"
              clearable
              style="width: 280px"
              @keyup.enter="search"
            />
          </el-form-item>
          <el-form-item label="当前状态">
            <el-select v-model="filters.driverStatus" placeholder="全部" clearable style="width: 130px">
              <el-option
                v-for="(label, value) in DriverStatusLabels"
                :key="value"
                :label="label"
                :value="Number(value)"
              />
            </el-select>
          </el-form-item>
          <el-form-item label="审核状态">
            <el-select v-model="filters.auditStatus" placeholder="全部" clearable style="width: 130px">
              <el-option
                v-for="(label, value) in DriverAuditStatusLabels"
                :key="value"
                :label="label"
                :value="Number(value)"
              />
            </el-select>
          </el-form-item>
          <el-form-item>
            <el-button type="primary" :loading="loading" @click="search">查询</el-button>
            <el-button @click="resetFilters">重置</el-button>
          </el-form-item>
        </el-form>

        <div class="muted list-tip">
          状态更新时间取司机档案最后更新时间（状态变更、资料修改与审核操作均会刷新）；
          平台侧可对「正常」档案执行禁用、对「禁用」档案恢复正常，已注销档案不可变更状态。
        </div>

        <el-table v-loading="loading" :data="items" border @sort-change="onSortChange">
          <el-table-column prop="id" label="ID" width="80" sortable="custom" />
          <el-table-column prop="driverNo" label="司机编号" min-width="190" show-overflow-tooltip sortable="custom" />
          <el-table-column prop="driverName" label="司机姓名" width="120" show-overflow-tooltip sortable="custom" />
          <el-table-column label="所属用户" min-width="170" show-overflow-tooltip>
            <template #default="{ row }">
              {{ row.userNickname }}（ID {{ row.userId }}）
              <div class="muted sub-text">{{ row.userNo }}</div>
            </template>
          </el-table-column>
          <el-table-column prop="driverStatus" label="当前状态" width="100" sortable="custom">
            <template #default="{ row }">
              <el-tag :type="statusTag(row.driverStatus)" size="small">
                {{ labelOf(DriverStatusLabels, row.driverStatus) }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column prop="auditStatus" label="审核状态" width="100" sortable="custom">
            <template #default="{ row }">
              <el-tag :type="auditTag(row.auditStatus)" size="small">
                {{ labelOf(DriverAuditStatusLabels, row.auditStatus) }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column prop="updatedAt" label="状态更新时间" width="160" sortable="custom">
            <template #default="{ row }">{{ formatDateTime(row.updatedAt) }}</template>
          </el-table-column>
          <el-table-column prop="createdAt" label="创建时间" width="160" sortable="custom">
            <template #default="{ row }">{{ formatDateTime(row.createdAt) }}</template>
          </el-table-column>
          <el-table-column label="操作" width="120" fixed="right">
            <template #default="{ row }">
              <el-button
                v-if="row.driverStatus === DriverStatus.Normal"
                link
                type="warning"
                :loading="changingId === row.id"
                @click="changeStatus(row, DriverStatus.Disabled)"
              >
                禁用
              </el-button>
              <el-button
                v-else-if="row.driverStatus === DriverStatus.Disabled"
                link
                type="primary"
                :loading="changingId === row.id"
                @click="changeStatus(row, DriverStatus.Normal)"
              >
                恢复正常
              </el-button>
              <span v-else class="muted">不可变更</span>
            </template>
          </el-table-column>
        </el-table>

        <div class="pagination-bar">
          <el-pagination
            v-model:current-page="pageNumber"
            v-model:page-size="pageSize"
            :total="total"
            :page-sizes="[10, 20, 50, 100]"
            layout="total, sizes, prev, pager, next"
            @current-change="load"
            @size-change="onSizeChange"
          />
        </div>
      </template>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { changeDriverPlatformStatusApi, getAdminDriversApi } from '@/api'
import { useAuthStore } from '@/stores/auth'
import {
  DriverAuditStatus,
  DriverAuditStatusLabels,
  DriverStatus,
  DriverStatusLabels,
  PermissionCodes,
  labelOf
} from '@/types/enums'
import type { AdminDriverListItemDto } from '@/types/models'
import { formatDateTime } from '@/utils/format'

const auth = useAuthStore()
const allowed = computed(() => auth.hasPermission(PermissionCodes.DriverAudit))

const loading = ref(false)
const changingId = ref<number | null>(null)
const items = ref<AdminDriverListItemDto[]>([])
const pageNumber = ref(1)
const pageSize = ref(20)
const total = ref(0)
const sortBy = ref('id')
const sortOrder = ref<'asc' | 'desc'>('desc')

const filters = reactive({
  keyword: '',
  driverStatus: null as number | null,
  auditStatus: null as number | null
})

function statusTag(status: number): 'success' | 'warning' | 'info' {
  if (status === DriverStatus.Normal) return 'success'
  if (status === DriverStatus.Disabled) return 'warning'
  return 'info'
}

function auditTag(status: number): 'success' | 'warning' | 'danger' | 'info' {
  if (status === DriverAuditStatus.Approved) return 'success'
  if (status === DriverAuditStatus.Pending) return 'warning'
  if (status === DriverAuditStatus.Rejected) return 'danger'
  return 'info'
}

onMounted(async () => {
  await auth.loadPermissions()
  if (allowed.value) {
    await load()
  }
})

async function load(): Promise<void> {
  loading.value = true
  try {
    const result = await getAdminDriversApi({
      pageNumber: pageNumber.value,
      pageSize: pageSize.value,
      keyword: filters.keyword.trim(),
      driverStatus: filters.driverStatus,
      auditStatus: filters.auditStatus,
      sortBy: sortBy.value,
      sortOrder: sortOrder.value
    })
    items.value = result.items
    total.value = result.totalCount
    if (items.value.length === 0 && pageNumber.value > 1) {
      pageNumber.value -= 1
      await load()
    }
  } catch {
    items.value = []
    total.value = 0
  } finally {
    loading.value = false
  }
}

function search(): void {
  pageNumber.value = 1
  void load()
}

function resetFilters(): void {
  filters.keyword = ''
  filters.driverStatus = null
  filters.auditStatus = null
  sortBy.value = 'id'
  sortOrder.value = 'desc'
  pageNumber.value = 1
  void load()
}

function onSizeChange(): void {
  pageNumber.value = 1
  void load()
}

function onSortChange({ prop, order }: { prop: string | null; order: string | null }): void {
  if (!prop || !order) {
    sortBy.value = 'id'
    sortOrder.value = 'desc'
  } else {
    sortBy.value = prop
    sortOrder.value = order === 'ascending' ? 'asc' : 'desc'
  }
  pageNumber.value = 1
  void load()
}

async function changeStatus(row: AdminDriverListItemDto, targetStatus: number): Promise<void> {
  const actionText = targetStatus === DriverStatus.Disabled ? '禁用' : '恢复正常'
  try {
    await ElMessageBox.confirm(
      `确认${actionText}司机「${row.driverName}」（${row.driverNo}）吗？` +
        (targetStatus === DriverStatus.Disabled
          ? '禁用后该司机不可报价或承接新业务。'
          : '恢复正常后该司机可继续使用司机身份。'),
      `司机状态变更：${actionText}`,
      { type: 'warning', confirmButtonText: `确认${actionText}`, cancelButtonText: '取消' }
    )
  } catch {
    return
  }

  changingId.value = row.id
  try {
    await changeDriverPlatformStatusApi(row.id, targetStatus, row.rowVersion)
    ElMessage.success(`已${actionText}司机「${row.driverName}」`)
    await load()
  } catch {
    // 错误提示由接口拦截器统一给出，刷新列表以同步最新 RowVersion。
    await load()
  } finally {
    changingId.value = null
  }
}
</script>

<style scoped>
.list-tip {
  margin-bottom: 10px;
  font-size: 12px;
  line-height: 1.7;
}

.sub-text {
  font-size: 12px;
}
</style>
