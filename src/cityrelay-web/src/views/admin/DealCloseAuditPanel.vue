<template>
  <div>
    <el-alert
      v-if="manualAuditEnabled === false"
      type="info"
      :closable="false"
      style="margin-bottom: 12px"
      title="成交解除无需人工审核：用户申请解除后系统将自动确认解除，此处仅保留历史待处理记录供人工一键处理。"
    >
      <el-button
        v-if="total > 0"
        type="warning"
        size="small"
        :loading="autoConfirming"
        style="margin-left: 12px"
        @click="autoConfirmAll"
      >
        一键自动确认全部待审核（{{ total }}）
      </el-button>
    </el-alert>
    <el-alert
      v-else-if="manualAuditEnabled === true"
      type="info"
      :closable="false"
      style="margin-bottom: 12px"
      title="成交解除需人工审核：用户申请解除后进入此处，由具备 DEAL_MANAGE 权限的管理员确认解除或拒绝解除。"
    />

    <div class="toolbar">
      <el-form :inline="true" @submit.prevent>
        <el-form-item label="关键字">
          <el-input
            v-model="filters.keyword"
            placeholder="成交编号 / 货源编号或标题 / 货主 / 司机 / 车牌"
            clearable
            style="width: 300px"
            @keyup.enter="search"
          />
        </el-form-item>
        <el-form-item>
          <el-button type="primary" :loading="loading" @click="search">查询</el-button>
          <el-button @click="resetFilters">重置</el-button>
        </el-form-item>
      </el-form>
      <el-button :loading="loading" @click="load">刷新</el-button>
    </div>

    <div class="muted list-tip">
      仅展示状态为「解除待确认」的成交记录。确认解除后成交变为已取消并记录关闭原因；拒绝解除后成交恢复生效中。解除或取消后货源保持已成交，不自动重新开放。
    </div>

    <el-table v-loading="loading" :data="items" border @sort-change="onSortChange">
      <el-table-column prop="id" label="ID" width="80" sortable="custom" />
      <el-table-column prop="dealNo" label="成交编号" min-width="190" show-overflow-tooltip sortable="custom" />
      <el-table-column label="货源" min-width="220" show-overflow-tooltip>
        <template #default="{ row }">
          <div>{{ row.freightTitleSnapshot }}</div>
          <div class="muted sub-text">{{ row.freightNo }}（ID {{ row.freightId }}）· {{ row.cargoNameSnapshot }}</div>
        </template>
      </el-table-column>
      <el-table-column label="货主" min-width="150" show-overflow-tooltip>
        <template #default="{ row }">
          {{ row.publisherNickname }}
          <div class="muted sub-text">用户 ID {{ row.publisherUserId }}</div>
        </template>
      </el-table-column>
      <el-table-column label="司机" min-width="150" show-overflow-tooltip>
        <template #default="{ row }">
          {{ row.driverName }}
          <div class="muted sub-text">司机 ID {{ row.driverId }} · 用户 ID {{ row.driverUserId }}</div>
        </template>
      </el-table-column>
      <el-table-column label="车辆" width="150">
        <template #default="{ row }">
          {{ row.vehiclePlateNumberSnapshot }}
          <div class="muted sub-text">{{ labelOf(VehicleTypeLabels, row.vehicleTypeSnapshot) }}</div>
        </template>
      </el-table-column>
      <el-table-column prop="dealAmount" label="成交金额" width="130" align="right" sortable="custom">
        <template #default="{ row }">{{ formatMoney(row.dealAmount, row.currencyCode) }}</template>
      </el-table-column>
      <el-table-column prop="dealStatus" label="状态" width="110" sortable="custom">
        <template #default="{ row }">
          <el-tag type="warning" size="small">
            {{ labelOf(FreightDealStatusLabels, row.dealStatus) }}
          </el-tag>
        </template>
      </el-table-column>
      <el-table-column label="申请解除" min-width="240">
        <template #default="{ row }">
          <div class="muted sub-text">
            {{ row.closeRequestedByNickname || '未知用户' }}（用户 ID {{ row.closeRequestedByUserId ?? '-' }}）
            · {{ formatDateTime(row.closeRequestedAt) }}
          </div>
          <div class="reason-text">{{ row.closeRequestReason || '-' }}</div>
        </template>
      </el-table-column>
      <el-table-column prop="acceptedAt" label="成交时间" width="160" sortable="custom">
        <template #default="{ row }">{{ formatDateTime(row.acceptedAt) }}</template>
      </el-table-column>
      <el-table-column label="操作" width="150" fixed="right">
        <template #default="{ row }">
          <el-button link type="primary" size="small" @click="openAction(row, 'confirm')">
            确认解除
          </el-button>
          <el-button link type="warning" size="small" @click="openAction(row, 'reject')">
            拒绝解除
          </el-button>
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

    <el-dialog
      v-model="actionVisible"
      :title="`解除审核：${actionText}`"
      width="540px"
      :close-on-click-modal="false"
      @closed="resetActionForm"
    >
      <div v-if="actionRow" class="muted action-target">
        订单 {{ actionRow.dealNo }} · {{ actionRow.freightTitleSnapshot }}（{{ actionRow.publisherNickname }} → {{ actionRow.driverName }}）
      </div>
      <div v-if="actionRow?.closeRequestReason" class="muted action-target">
        申请解除原因：{{ actionRow.closeRequestReason }}
      </div>
      <el-form label-width="90px" @submit.prevent>
        <el-form-item :label="`${actionText}原因`" required>
          <el-input
            v-model="actionForm.reason"
            type="textarea"
            :rows="3"
            maxlength="500"
            show-word-limit
            :placeholder="reasonPlaceholder"
          />
        </el-form-item>
        <el-form-item label="备注">
          <el-input
            v-model="actionForm.remark"
            type="textarea"
            :rows="2"
            maxlength="500"
            show-word-limit
            placeholder="可选"
          />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="actionVisible = false">取消</el-button>
        <el-button
          :type="actionMode === 'confirm' ? 'primary' : 'warning'"
          :loading="actionSubmitting"
          @click="submitAction"
        >
          确认{{ actionText }}
        </el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import {
  autoConfirmPendingDealCloseApi,
  confirmDealCloseApi,
  getAdminDealsApi,
  getDealCloseReviewToggleApi,
  rejectDealCloseApi
} from '@/api'
import {
  FreightDealStatus,
  FreightDealStatusLabels,
  VehicleTypeLabels,
  labelOf
} from '@/types/enums'
import type { AdminDealListItemDto } from '@/types/models'
import { formatDateTime, formatMoney } from '@/utils/format'

const loading = ref(false)
const autoConfirming = ref(false)
const manualAuditEnabled = ref<boolean | null>(null)
const items = ref<AdminDealListItemDto[]>([])
const pageNumber = ref(1)
const pageSize = ref(20)
const total = ref(0)
const sortBy = ref('id')
const sortOrder = ref<'asc' | 'desc'>('desc')

const filters = reactive({
  keyword: ''
})

type DealActionMode = 'confirm' | 'reject'

const actionMeta: Record<DealActionMode, { text: string; reasonPlaceholder: string }> = {
  confirm: { text: '确认解除', reasonPlaceholder: '请填写确认解除原因（必填，将写入关闭原因）' },
  reject: { text: '拒绝解除', reasonPlaceholder: '请填写拒绝解除原因（必填）' }
}

const actionVisible = ref(false)
const actionSubmitting = ref(false)
const actionMode = ref<DealActionMode>('confirm')
const actionRow = ref<AdminDealListItemDto | null>(null)
const actionForm = reactive({
  reason: '',
  remark: ''
})

const actionText = computed(() => actionMeta[actionMode.value].text)
const reasonPlaceholder = computed(() => actionMeta[actionMode.value].reasonPlaceholder)

function openAction(row: AdminDealListItemDto, mode: DealActionMode): void {
  actionRow.value = row
  actionMode.value = mode
  resetActionForm()
  actionVisible.value = true
}

function resetActionForm(): void {
  actionForm.reason = ''
  actionForm.remark = ''
}

async function submitAction(): Promise<void> {
  const row = actionRow.value
  if (!row) {
    return
  }

  const reason = actionForm.reason.trim()
  if (!reason) {
    ElMessage.warning(`${actionText.value}必须填写原因`)
    return
  }

  const payload = {
    reason,
    remark: actionForm.remark.trim() || null
  }

  actionSubmitting.value = true
  try {
    if (actionMode.value === 'confirm') {
      await confirmDealCloseApi(row.id, payload)
    } else {
      await rejectDealCloseApi(row.id, payload)
    }
    ElMessage.success(`已${actionText.value}`)
    actionVisible.value = false
    await load()
  } catch {
    // 错误提示由接口拦截器统一给出，刷新列表以同步最新成交状态。
    await load()
  } finally {
    actionSubmitting.value = false
  }
}

async function autoConfirmAll(): Promise<void> {
  try {
    await ElMessageBox.confirm(
      '确认将当前全部待审核的解除申请自动确认解除吗？解除后成交状态变为已取消，且操作不可撤销。',
      '一键自动确认',
      { type: 'warning', confirmButtonText: '确认自动确认' }
    )
  } catch {
    return
  }
  autoConfirming.value = true
  try {
    const result = await autoConfirmPendingDealCloseApi()
    if (result.confirmedCount === 0) {
      ElMessage.info('当前没有待审核的解除申请')
    } else {
      ElMessage.success(`已自动确认 ${result.confirmedCount} 条待审核解除申请`)
    }
    await load()
  } catch {
    await load()
  } finally {
    autoConfirming.value = false
  }
}

onMounted(async () => {
  await load()
})

async function load(): Promise<void> {
  loading.value = true
  try {
    const [page, toggle] = await Promise.all([
      getAdminDealsApi({
        pageNumber: pageNumber.value,
        pageSize: pageSize.value,
        keyword: filters.keyword.trim(),
        dealStatus: FreightDealStatus.CancellationPending,
        sortBy: sortBy.value,
        sortOrder: sortOrder.value
      }),
      getDealCloseReviewToggleApi()
    ])
    items.value = page.items
    total.value = page.totalCount
    manualAuditEnabled.value = toggle.manualAuditEnabled
    if (items.value.length === 0 && pageNumber.value > 1) {
      pageNumber.value -= 1
      await load()
    }
  } catch {
    items.value = []
    total.value = 0
    manualAuditEnabled.value = null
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
</script>

<style scoped>
.list-tip {
  margin-bottom: 10px;
  font-size: 12px;
}

.sub-text {
  font-size: 12px;
}

.reason-text {
  margin-top: 2px;
  line-height: 1.5;
  word-break: break-all;
}

.action-target {
  margin-bottom: 12px;
  line-height: 1.6;
}
</style>
