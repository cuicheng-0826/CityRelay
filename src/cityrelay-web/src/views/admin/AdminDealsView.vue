<template>
  <div class="page-container admin-page">
    <div class="page-card">
      <el-alert
        v-if="auth.permissionsLoaded && !allowed"
        type="warning"
        :closable="false"
        title="当前账号没有后台订单列表查看权限（需要 DEAL_MANAGE）。"
      />
      <div v-else-if="!auth.permissionsLoaded" class="empty-tip">正在加载权限…</div>
      <template v-else>
        <div class="page-header">
          <h3>全部订单</h3>
          <el-button :loading="loading" @click="load">刷新</el-button>
        </div>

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
          <el-form-item label="成交状态">
            <el-select v-model="filters.dealStatus" placeholder="全部" clearable style="width: 140px">
              <el-option
                v-for="(label, value) in FreightDealStatusLabels"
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
          一期「订单」指货主接受司机报价后形成的撮合成交记录（FreightDeals），仅表示撮合达成，不代表运输履约。生效中可取消成交；解除待确认可确认解除、拒绝解除或取消成交。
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
              <el-tag :type="statusTag(row.dealStatus)" size="small">
                {{ labelOf(FreightDealStatusLabels, row.dealStatus) }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column prop="acceptedAt" label="成交时间" width="160" sortable="custom">
            <template #default="{ row }">{{ formatDateTime(row.acceptedAt) }}</template>
          </el-table-column>
          <el-table-column prop="createdAt" label="创建时间" width="160" sortable="custom">
            <template #default="{ row }">{{ formatDateTime(row.createdAt) }}</template>
          </el-table-column>
          <el-table-column label="操作" width="230" fixed="right">
            <template #default="{ row }">
              <template v-if="row.dealStatus === FreightDealStatus.Active">
                <el-button link type="danger" size="small" @click="openAction(row, 'cancel')">
                  取消成交
                </el-button>
              </template>
              <template v-else-if="row.dealStatus === FreightDealStatus.CancellationPending">
                <el-button link type="primary" size="small" @click="openAction(row, 'confirm')">
                  确认解除
                </el-button>
                <el-button link type="warning" size="small" @click="openAction(row, 'reject')">
                  拒绝解除
                </el-button>
                <el-button link type="danger" size="small" @click="openAction(row, 'cancel')">
                  取消成交
                </el-button>
              </template>
              <span v-else class="muted">已终结</span>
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

    <el-dialog
      v-model="actionVisible"
      :title="`订单操作：${actionText}`"
      width="540px"
      :close-on-click-modal="false"
      @closed="resetActionForm"
    >
      <div v-if="actionRow" class="muted action-target">
        订单 {{ actionRow.dealNo }} · {{ actionRow.freightTitleSnapshot }}（{{ actionRow.publisherNickname }} → {{ actionRow.driverName }}）
      </div>
      <el-form label-width="80px" @submit.prevent>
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
        <el-button type="primary" :loading="actionSubmitting" @click="submitAction">
          确认{{ actionText }}
        </el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { ElMessage } from 'element-plus'
import {
  cancelDealApi,
  confirmDealCloseApi,
  getAdminDealsApi,
  rejectDealCloseApi
} from '@/api'
import { useAuthStore } from '@/stores/auth'
import {
  FreightDealStatus,
  FreightDealStatusLabels,
  PermissionCodes,
  VehicleTypeLabels,
  labelOf
} from '@/types/enums'
import type { AdminDealListItemDto } from '@/types/models'
import { formatDateTime, formatMoney } from '@/utils/format'

const auth = useAuthStore()
const allowed = computed(() => auth.hasPermission(PermissionCodes.DealManage))

const loading = ref(false)
const items = ref<AdminDealListItemDto[]>([])
const pageNumber = ref(1)
const pageSize = ref(20)
const total = ref(0)
const sortBy = ref('id')
const sortOrder = ref<'asc' | 'desc'>('desc')

const filters = reactive({
  keyword: '',
  dealStatus: null as number | null
})

type DealActionMode = 'cancel' | 'confirm' | 'reject'

const actionMeta: Record<DealActionMode, { text: string; reasonPlaceholder: string }> = {
  cancel: { text: '取消成交', reasonPlaceholder: '请填写取消原因（必填）' },
  confirm: { text: '确认解除', reasonPlaceholder: '请填写确认解除原因（必填，将写入关闭原因）' },
  reject: { text: '拒绝解除', reasonPlaceholder: '请填写拒绝解除原因（必填）' }
}

const actionVisible = ref(false)
const actionSubmitting = ref(false)
const actionMode = ref<DealActionMode>('cancel')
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
    if (actionMode.value === 'cancel') {
      await cancelDealApi(row.id, payload)
    } else if (actionMode.value === 'confirm') {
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

function statusTag(status: number): 'success' | 'warning' | 'info' {
  if (status === FreightDealStatus.Active) return 'success'
  if (status === FreightDealStatus.CancellationPending) return 'warning'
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
    const result = await getAdminDealsApi({
      pageNumber: pageNumber.value,
      pageSize: pageSize.value,
      keyword: filters.keyword.trim(),
      dealStatus: filters.dealStatus,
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
  filters.dealStatus = null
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

.action-target {
  margin-bottom: 12px;
  line-height: 1.6;
}
</style>
