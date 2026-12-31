<template>
  <div class="page-container">
    <div v-if="loading" class="page-card empty-tip">加载中…</div>

    <template v-else-if="quotation">
      <div class="page-card">
        <div class="page-header">
          <h3>报价详情</h3>
          <el-space wrap>
            <el-button v-if="freight" @click="router.push(`/freights/${quotation.freightId}`)">
              查看货源
            </el-button>
            <el-button v-else @click="router.push(`/browse/${quotation.freightId}`)">
              查看货源
            </el-button>
            <el-button
              v-if="isDriver && canModifyAmount"
              @click="openDialog('modify')"
            >
              修改金额
            </el-button>
            <el-button
              v-if="isDriver && canCounterOffer"
              type="primary"
              @click="openDialog('counter')"
            >
              还价
            </el-button>
            <el-button
              v-if="isDriver && canAcceptProposal"
              type="success"
              :loading="actionLoading"
              @click="acceptProposal"
            >
              接受货主议价
            </el-button>
            <el-button
              v-if="isDriver && canWithdraw"
              type="danger"
              :loading="actionLoading"
              @click="withdraw"
            >
              撤回报价
            </el-button>
            <el-button
              v-if="isShipper && canShipperAccept"
              type="success"
              :loading="actionLoading"
              @click="acceptQuotation"
            >
              接受报价
            </el-button>
            <el-button
              v-if="isShipper && canShipperNegotiate"
              type="primary"
              @click="openDialog('negotiate')"
            >
              发起议价
            </el-button>
            <el-button
              v-if="isShipper && canShipperAccept"
              type="danger"
              @click="openDialog('reject')"
            >
              拒绝报价
            </el-button>
          </el-space>
        </div>

        <el-descriptions :column="3" border>
          <el-descriptions-item label="报价编号">{{ quotation.quotationNo }}</el-descriptions-item>
          <el-descriptions-item label="报价状态">
            <el-tag :type="statusTag(quotation.quotationStatus)" size="small">
              {{ labelOf(QuotationStatusLabels, quotation.quotationStatus) }}
            </el-tag>
          </el-descriptions-item>
          <el-descriptions-item label="是否有效">
            {{ quotation.isActive ? '有效' : '已失效' }}
          </el-descriptions-item>
          <el-descriptions-item label="货源 ID">{{ quotation.freightId }}</el-descriptions-item>
          <el-descriptions-item label="货源版本">V{{ quotation.freightVersion }}</el-descriptions-item>
          <el-descriptions-item label="议价轮次">{{ quotation.negotiationRound }}</el-descriptions-item>
          <el-descriptions-item label="报价金额">
            {{ formatMoney(quotation.quotationAmount, quotation.currencyCode) }}
          </el-descriptions-item>
          <el-descriptions-item label="报价车辆">
            {{ quotation.vehiclePlateNumberSnapshot }}
            （{{ labelOf(VehicleTypeLabels, quotation.vehicleTypeSnapshot) }}）
          </el-descriptions-item>
          <el-descriptions-item label="司机档案 ID">{{ quotation.driverId }}</el-descriptions-item>
          <el-descriptions-item label="报价备注" :span="3">
            {{ quotation.quotationRemark || '-' }}
          </el-descriptions-item>
          <el-descriptions-item label="提交时间">{{ formatDateTime(quotation.submittedAt) }}</el-descriptions-item>
          <el-descriptions-item label="最近议价时间">
            {{ formatDateTime(quotation.lastNegotiatedAt) }}
          </el-descriptions-item>
          <el-descriptions-item label="接受时间">{{ formatDateTime(quotation.acceptedAt) }}</el-descriptions-item>
          <el-descriptions-item label="拒绝时间">{{ formatDateTime(quotation.rejectedAt) }}</el-descriptions-item>
          <el-descriptions-item label="撤回时间">{{ formatDateTime(quotation.withdrawnAt) }}</el-descriptions-item>
          <el-descriptions-item label="失效时间">{{ formatDateTime(quotation.invalidatedAt) }}</el-descriptions-item>
        </el-descriptions>
      </div>

      <div class="page-card">
        <h3>报价历史</h3>
        <el-table v-loading="loadingHistory" :data="history" border>
          <el-table-column prop="sequenceNumber" label="序号" width="70" />
          <el-table-column label="动作" width="140">
            <template #default="{ row }">{{ labelOf(QuotationActionTypeLabels, row.actionType) }}</template>
          </el-table-column>
          <el-table-column label="金额变化" width="200">
            <template #default="{ row }">
              {{ row.previousAmount !== null ? formatMoney(row.previousAmount, quotation.currencyCode) : '-' }}
              →
              {{ row.currentAmount !== null ? formatMoney(row.currentAmount, quotation.currencyCode) : '-' }}
            </template>
          </el-table-column>
          <el-table-column label="状态变化" width="200">
            <template #default="{ row }">
              {{ row.previousStatus === null ? '-' : labelOf(QuotationStatusLabels, row.previousStatus) }}
              →
              {{ row.currentStatus === null ? '-' : labelOf(QuotationStatusLabels, row.currentStatus) }}
            </template>
          </el-table-column>
          <el-table-column label="操作人类型" width="140">
            <template #default="{ row }">{{ labelOf(OperatorTypeLabels, row.operatorType) }}</template>
          </el-table-column>
          <el-table-column label="说明" min-width="160">
            <template #default="{ row }">{{ row.remark || '-' }}</template>
          </el-table-column>
          <el-table-column label="时间" width="180">
            <template #default="{ row }">{{ formatDateTime(row.createdAt) }}</template>
          </el-table-column>
        </el-table>
      </div>
    </template>

    <div v-else class="page-card empty-tip">报价不存在或无权查看。</div>

    <el-dialog v-model="dialogVisible" :title="dialogTitle" width="460px">
      <el-form label-width="90px" @submit.prevent>
        <el-form-item v-if="dialogMode !== 'reject'" label="金额" required>
          <el-input-number v-model="dialogAmount" :min="0" :precision="2" :step="10" style="width: 100%" />
        </el-form-item>
        <el-form-item :label="dialogMode === 'reject' ? '拒绝原因' : '说明'">
          <el-input v-model="dialogRemark" type="textarea" :rows="3" maxlength="500" placeholder="选填" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="dialogVisible = false">取消</el-button>
        <el-button type="primary" :loading="actionLoading" @click="confirmDialog">确定</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ElMessage, ElMessageBox } from 'element-plus'
import { useAuthStore } from '@/stores/auth'
import {
  acceptQuotationApi,
  acceptShipperProposalApi,
  counterOfferApi,
  getQuotationApi,
  getQuotationHistoryApi,
  modifyQuotationAmountApi,
  proposeNegotiationApi,
  rejectQuotationApi,
  tryGetFreightApi,
  withdrawQuotationApi
} from '@/api'
import type { FreightDto, QuotationDto, QuotationRecordDto } from '@/types/models'
import {
  OperatorTypeLabels,
  QuotationActionTypeLabels,
  QuotationStatus,
  QuotationStatusLabels,
  VehicleTypeLabels,
  labelOf
} from '@/types/enums'
import { formatDateTime, formatMoney } from '@/utils/format'

type DialogMode = 'modify' | 'counter' | 'negotiate' | 'reject'

const route = useRoute()
const router = useRouter()
const auth = useAuthStore()

const quotationId = computed(() => Number(route.params.quotationId))
const loading = ref(true)
const loadingHistory = ref(false)
const actionLoading = ref(false)
const quotation = ref<QuotationDto | null>(null)
const history = ref<QuotationRecordDto[]>([])
const freight = ref<FreightDto | null>(null)

const dialogVisible = ref(false)
const dialogMode = ref<DialogMode>('modify')
const dialogAmount = ref<number | null>(null)
const dialogRemark = ref('')

const isDriver = computed(
  () => !!quotation.value && !!auth.driver && auth.driver.id === quotation.value.driverId
)

const isShipper = computed(
  () =>
    !!quotation.value &&
    !!freight.value &&
    !!auth.user &&
    freight.value.publisherUserId === auth.user.userId
)

const isActive = computed(() => quotation.value?.isActive === true)

const canModifyAmount = computed(
  () => isActive.value && quotation.value?.quotationStatus === QuotationStatus.PendingShipperConfirmation
)

const canCounterOffer = computed(
  () => isActive.value && quotation.value?.quotationStatus === QuotationStatus.Negotiating
)

const canAcceptProposal = computed(
  () => isActive.value && quotation.value?.quotationStatus === QuotationStatus.Negotiating
)

const canWithdraw = computed(
  () =>
    isActive.value &&
    (quotation.value?.quotationStatus === QuotationStatus.PendingShipperConfirmation ||
      quotation.value?.quotationStatus === QuotationStatus.Negotiating)
)

const canShipperAccept = computed(
  () =>
    isActive.value &&
    (quotation.value?.quotationStatus === QuotationStatus.PendingShipperConfirmation ||
      quotation.value?.quotationStatus === QuotationStatus.Negotiating)
)

const canShipperNegotiate = computed(
  () => isActive.value && quotation.value?.quotationStatus === QuotationStatus.PendingShipperConfirmation
)

const dialogTitle = computed(() => {
  if (dialogMode.value === 'modify') return '修改报价金额'
  if (dialogMode.value === 'counter') return '还价'
  if (dialogMode.value === 'negotiate') return '发起议价'
  return '拒绝报价'
})

function statusTag(status: number): 'success' | 'warning' | 'info' | 'danger' {
  if (status === QuotationStatus.Accepted || status === QuotationStatus.Dealed) return 'success'
  if (status === QuotationStatus.PendingShipperConfirmation || status === QuotationStatus.Negotiating) {
    return 'warning'
  }
  if (status === QuotationStatus.Rejected) return 'danger'
  return 'info'
}

onMounted(async () => {
  await auth.loadDriver(true).catch(() => undefined)
  await loadQuotation()
  if (quotation.value) {
    freight.value = await tryGetFreightApi(quotation.value.freightId)
    await loadHistory()
  }
})

async function loadQuotation(): Promise<void> {
  loading.value = true
  try {
    quotation.value = await getQuotationApi(quotationId.value)
  } catch {
    quotation.value = null
  } finally {
    loading.value = false
  }
}

async function loadHistory(): Promise<void> {
  loadingHistory.value = true
  try {
    history.value = await getQuotationHistoryApi(quotationId.value)
  } catch {
    history.value = []
  } finally {
    loadingHistory.value = false
  }
}

function openDialog(mode: DialogMode): void {
  dialogMode.value = mode
  dialogAmount.value = null
  dialogRemark.value = ''
  dialogVisible.value = true
}

async function confirmDialog(): Promise<void> {
  const current = quotation.value
  if (!current) return
  if (dialogMode.value !== 'reject') {
    if (dialogAmount.value === null || dialogAmount.value <= 0) {
      ElMessage.warning('请输入大于零的金额')
      return
    }
  }
  actionLoading.value = true
  try {
    const remark = dialogRemark.value.trim() || null
    if (dialogMode.value === 'modify') {
      await modifyQuotationAmountApi(current.id, {
        quotationAmount: dialogAmount.value as number,
        remark
      })
      ElMessage.success('报价金额已修改')
    } else if (dialogMode.value === 'counter') {
      await counterOfferApi(current.id, {
        proposedAmount: dialogAmount.value as number,
        remark
      })
      ElMessage.success('已还价')
    } else if (dialogMode.value === 'negotiate') {
      await proposeNegotiationApi(current.id, {
        proposedAmount: dialogAmount.value as number,
        remark
      })
      ElMessage.success('已发起议价')
    } else {
      await rejectQuotationApi(current.id, { reason: remark })
      ElMessage.success('已拒绝报价')
    }
    dialogVisible.value = false
    await loadQuotation()
    await loadHistory()
  } catch {
    // 已统一提示。
  } finally {
    actionLoading.value = false
  }
}

async function acceptProposal(): Promise<void> {
  const current = quotation.value
  if (!current) return
  try {
    await ElMessageBox.confirm('确认接受货主当前提出的议价金额吗？', '接受货主议价', {
      type: 'info'
    })
  } catch {
    return
  }
  actionLoading.value = true
  try {
    await acceptShipperProposalApi(current.id)
    ElMessage.success('已接受货主议价')
    await loadQuotation()
    await loadHistory()
  } catch {
    // 已统一提示。
  } finally {
    actionLoading.value = false
  }
}

async function withdraw(): Promise<void> {
  const current = quotation.value
  if (!current) return
  try {
    await ElMessageBox.confirm('确认撤回报价吗？', '撤回报价', { type: 'warning' })
  } catch {
    return
  }
  actionLoading.value = true
  try {
    await withdrawQuotationApi(current.id)
    ElMessage.success('已撤回报价')
    await loadQuotation()
    await loadHistory()
  } catch {
    // 已统一提示。
  } finally {
    actionLoading.value = false
  }
}

async function acceptQuotation(): Promise<void> {
  const current = quotation.value
  if (!current) return
  try {
    await ElMessageBox.confirm(
      `确认接受该报价（${formatMoney(current.quotationAmount, current.currencyCode)}）并创建成交记录吗？`,
      '接受报价',
      { type: 'warning' }
    )
  } catch {
    return
  }
  actionLoading.value = true
  try {
    await acceptQuotationApi(current.id)
    ElMessage.success('已接受报价并创建成交')
    await loadQuotation()
    await loadHistory()
  } catch {
    // 已统一提示。
  } finally {
    actionLoading.value = false
  }
}
</script>
