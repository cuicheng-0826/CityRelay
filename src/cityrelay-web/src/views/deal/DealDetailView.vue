<template>
  <div class="page-container">
    <div v-if="loading" class="page-card empty-tip">加载中…</div>

    <template v-else-if="deal">
      <div class="page-card">
        <div class="page-header">
          <h3>成交详情</h3>
          <el-space wrap>
            <el-button @click="router.push(`/freights/${deal.freightId}`)">查看货源</el-button>
            <el-button @click="router.push(`/quotations/${deal.quotationId}`)">查看报价</el-button>
            <el-button
              v-if="deal.dealStatus === FreightDealStatus.Active"
              type="warning"
              @click="openCloseDialog"
            >
              申请解除成交
            </el-button>
          </el-space>
        </div>

        <el-alert
          v-if="deal.dealStatus === FreightDealStatus.CancellationPending"
          type="warning"
          :closable="false"
          style="margin-bottom: 12px"
          :title="`已由用户 #${deal.closeRequestedByUserId ?? '-'} 于 ${formatDateTime(deal.closeRequestedAt)} 申请解除，原因：${deal.closeRequestReason || '-'}。等待平台后台审核处理。`"
        />
        <el-alert
          v-if="deal.dealStatus === FreightDealStatus.Active"
          type="info"
          :closable="false"
          style="margin-bottom: 12px"
          title="解除成交需先由货主或司机发起申请，再由平台后台确认或拒绝；平台后台也可直接取消成交。"
        />

        <el-descriptions :column="3" border>
          <el-descriptions-item label="成交编号">{{ deal.dealNo }}</el-descriptions-item>
          <el-descriptions-item label="成交状态">
            <el-tag :type="statusTag(deal.dealStatus)" size="small">
              {{ labelOf(FreightDealStatusLabels, deal.dealStatus) }}
            </el-tag>
          </el-descriptions-item>
          <el-descriptions-item label="成交金额">
            {{ formatMoney(deal.dealAmount, deal.currencyCode) }}
          </el-descriptions-item>
          <el-descriptions-item label="货源 ID">{{ deal.freightId }}</el-descriptions-item>
          <el-descriptions-item label="报价 ID">{{ deal.quotationId }}</el-descriptions-item>
          <el-descriptions-item label="货源版本">V{{ deal.freightVersion }}</el-descriptions-item>
          <el-descriptions-item label="货主用户 ID">{{ deal.publisherUserId }}</el-descriptions-item>
          <el-descriptions-item label="司机档案 ID">{{ deal.driverId }}</el-descriptions-item>
          <el-descriptions-item label="车辆 ID">{{ deal.vehicleId }}</el-descriptions-item>
          <el-descriptions-item label="成交时间">{{ formatDateTime(deal.acceptedAt) }}</el-descriptions-item>
          <el-descriptions-item label="关闭时间">{{ formatDateTime(deal.closedAt) }}</el-descriptions-item>
          <el-descriptions-item label="关闭原因">{{ deal.closeReason || '-' }}</el-descriptions-item>
          <el-descriptions-item label="货源标题快照" :span="2">
            {{ deal.freightTitleSnapshot }}
          </el-descriptions-item>
          <el-descriptions-item label="货物名称快照">{{ deal.cargoNameSnapshot }}</el-descriptions-item>
          <el-descriptions-item label="车辆快照">
            {{ deal.vehiclePlateNumberSnapshot }}
            （{{ labelOf(VehicleTypeLabels, deal.vehicleTypeSnapshot) }}）
          </el-descriptions-item>
          <el-descriptions-item label="起点快照">
            {{ deal.originProvinceCodeSnapshot }} / {{ deal.originCityCodeSnapshot }}
          </el-descriptions-item>
          <el-descriptions-item label="终点快照">
            {{ deal.destinationProvinceCodeSnapshot }} / {{ deal.destinationCityCodeSnapshot }}
          </el-descriptions-item>
          <el-descriptions-item label="备注">{{ deal.dealRemark || '-' }}</el-descriptions-item>
        </el-descriptions>
      </div>

      <div class="page-card">
        <h3>成交历史</h3>
        <el-table v-loading="loadingRecords" :data="records" border>
          <el-table-column prop="sequenceNumber" label="序号" width="70" />
          <el-table-column label="动作" width="120">
            <template #default="{ row }">{{ labelOf(FreightDealActionTypeLabels, row.actionType) }}</template>
          </el-table-column>
          <el-table-column label="状态变化" width="200">
            <template #default="{ row }">
              {{ row.previousDealStatus === null ? '-' : labelOf(FreightDealStatusLabels, row.previousDealStatus) }}
              →
              {{ labelOf(FreightDealStatusLabels, row.currentDealStatus) }}
            </template>
          </el-table-column>
          <el-table-column label="操作人类型" width="140">
            <template #default="{ row }">{{ labelOf(OperatorTypeLabels, row.operatorType) }}</template>
          </el-table-column>
          <el-table-column label="原因" min-width="160">
            <template #default="{ row }">{{ row.reason || '-' }}</template>
          </el-table-column>
          <el-table-column label="备注" min-width="140">
            <template #default="{ row }">{{ row.remark || '-' }}</template>
          </el-table-column>
          <el-table-column label="时间" width="180">
            <template #default="{ row }">{{ formatDateTime(row.createdAt) }}</template>
          </el-table-column>
        </el-table>
      </div>
    </template>

    <div v-else class="page-card empty-tip">成交记录不存在或无权查看。</div>

    <el-dialog v-model="closeDialogVisible" title="申请解除成交" width="480px">
      <el-form label-width="80px" @submit.prevent>
        <el-form-item label="解除原因" required>
          <el-input v-model="closeReason" type="textarea" :rows="3" maxlength="500" placeholder="必填" />
        </el-form-item>
        <el-form-item label="备注">
          <el-input v-model="closeRemark" type="textarea" :rows="2" maxlength="500" placeholder="选填" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="closeDialogVisible = false">取消</el-button>
        <el-button type="primary" :loading="actionLoading" @click="submitCloseRequest">提交申请</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ElMessage, ElMessageBox } from 'element-plus'
import { getDealApi, getDealRecordsApi, requestDealCloseApi } from '@/api'
import type { FreightDealDto, FreightDealRecordDto } from '@/types/models'
import {
  FreightDealActionTypeLabels,
  FreightDealStatus,
  FreightDealStatusLabels,
  OperatorTypeLabels,
  VehicleTypeLabels,
  labelOf
} from '@/types/enums'
import { formatDateTime, formatMoney } from '@/utils/format'

const route = useRoute()
const router = useRouter()

const dealId = computed(() => Number(route.params.dealId))
const loading = ref(true)
const loadingRecords = ref(false)
const deal = ref<FreightDealDto | null>(null)
const records = ref<FreightDealRecordDto[]>([])
const closeDialogVisible = ref(false)
const closeReason = ref('')
const closeRemark = ref('')
const actionLoading = ref(false)

function statusTag(status: number): 'success' | 'warning' | 'info' | 'danger' {
  if (status === FreightDealStatus.Active) return 'success'
  if (status === FreightDealStatus.CancellationPending) return 'warning'
  return 'info'
}

onMounted(async () => {
  await loadDeal()
  await loadRecords()
})

async function loadDeal(): Promise<void> {
  loading.value = true
  try {
    deal.value = await getDealApi(dealId.value)
  } catch {
    deal.value = null
  } finally {
    loading.value = false
  }
}

async function loadRecords(): Promise<void> {
  loadingRecords.value = true
  try {
    records.value = await getDealRecordsApi(dealId.value)
  } catch {
    records.value = []
  } finally {
    loadingRecords.value = false
  }
}

function openCloseDialog(): void {
  closeReason.value = ''
  closeRemark.value = ''
  closeDialogVisible.value = true
}

async function submitCloseRequest(): Promise<void> {
  if (!closeReason.value.trim()) {
    ElMessage.warning('请输入解除原因')
    return
  }
  try {
    await ElMessageBox.confirm('确认提交解除成交申请吗？', '申请解除成交', { type: 'warning' })
  } catch {
    return
  }
  actionLoading.value = true
  try {
    await requestDealCloseApi(dealId.value, {
      reason: closeReason.value.trim(),
      remark: closeRemark.value.trim() || null
    })
    closeDialogVisible.value = false
    ElMessage.success('解除申请已提交')
    await loadDeal()
    await loadRecords()
  } catch {
    // 已统一提示。
  } finally {
    actionLoading.value = false
  }
}
</script>
